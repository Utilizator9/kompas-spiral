# -*- coding: utf-8 -*-
# Установка «Спирали» для КОМПАС-3D (v22 и новее).
#   python install.py            — самая свежая обнаруженная версия КОМПАСа
#   python install.py 23         — конкретная версия (v23)
#   python install.py --all      — все обнаруженные версии
# Делает: копирует dll+xml+interop в <КОМПАС>\Libs\KompasSpiral, регистрирует
# COM в HKCU, проверяет активацию. Для Program Files нужны права администратора.
import ctypes, ctypes.wintypes as wt
import glob, os, re, shutil, subprocess, sys, winreg

CLS = "{9F4C1D77-52B8-4C6A-9E3D-4B7A2C8E55A1}"
APP_ID = "APP_KompasSpiral"
KIT_ID = "KompasSpiral.rtw"   # id строки в KOMPAS.kit.config (проверено на v22)
HERE = os.path.dirname(os.path.abspath(__file__))
DLL_NAME = "KompasSpiral.dll"
log_lines = []

def out(s):
    print(s)
    log_lines.append(s)

def find_kompas():
    found = {}
    for path in (r"SOFTWARE\ASCON\KOMPAS-3D",
                 r"SOFTWARE\WOW6432Node\ASCON\KOMPAS-3D"):
        try:
            k = winreg.OpenKey(winreg.HKEY_LOCAL_MACHINE, path)
        except OSError:
            continue
        for i in range(64):
            try:
                sub = winreg.EnumKey(k, i)
            except OSError:
                break
            if not sub.isdigit():
                continue
            try:
                sk = winreg.OpenKey(k, sub)
                p, _ = winreg.QueryValueEx(sk, "Path")
                if os.path.isdir(p):
                    found[int(sub)] = p.rstrip("\\")
                sk.Close()
            except OSError:
                pass
        k.Close()
    root = os.path.join(os.environ.get("ProgramFiles", r"C:\Program Files"), "ASCON")
    for d in glob.glob(os.path.join(root, "KOMPAS-3D v*")):
        m = re.search(r"v(\d+)$", d)
        if m and int(m.group(1)) not in found:
            found[int(m.group(1))] = d
    return sorted(found.items())

def src_files():
    dirs = [HERE, os.path.join(HERE, "build"), os.path.join(HERE, "src"),
            os.path.join(HERE, "KompasSpiral"),
            os.path.join(HERE, "deploy", "KompasSpiral")]
    main = xml = rtw = None
    extra = []
    for d in dirs:
        if main is None and os.path.isfile(os.path.join(d, DLL_NAME)):
            main = os.path.join(d, DLL_NAME)
        if xml is None and os.path.isfile(os.path.join(d, "KompasSpiral.xml")):
            xml = os.path.join(d, "KompasSpiral.xml")
        if rtw is None and os.path.isfile(os.path.join(d, "KompasSpiral.rtw")):
            rtw = os.path.join(d, "KompasSpiral.rtw")
        for libname in ("lib", "interop"):
            libd = os.path.join(d, libname)
            if os.path.isdir(libd):
                extra += glob.glob(os.path.join(libd, "*.dll"))
        klib = os.path.join(d, "KompasLibrary.dll")
        if os.path.isfile(klib):
            extra.append(klib)
    # одна dll по имени: первый найденный каталог важнее
    # (порядок dirs: build -> src -> deploy; иначе src/lib перетирает
    #  свежие interop из build/interop при копировании в Libs)
    seen, dedup = set(), []
    for p in extra:
        b = os.path.basename(p).lower()
        if b not in seen:
            seen.add(b)
            dedup.append(p)
    extra = dedup
    if main is None:
        raise SystemExit("Не найден %s (соберите build\\build.bat или распакуйте архив целиком)" % DLL_NAME)
    if xml is None:
        raise SystemExit("Не найден KompasSpiral.xml")
    return main, xml, extra, rtw

def install_one(ver, kpath, files):
    dst = os.path.join(kpath, "Libs", "KompasSpiral")
    try:
        os.makedirs(dst, exist_ok=True)
        for p in files:
            shutil.copy2(p, os.path.join(dst, os.path.basename(p)))
        out("v%d: файлы скопированы в %s" % (ver, dst))
        return dst
    except PermissionError:
        # AppData-фолбэков НЕТ: приложение живёт только в <КОМПАС>\Libs.
        # Готовим комплект рядом со скриптом — пользователь копирует сам.
        stage = os.path.join(HERE, "deploy", "KompasSpiral")
        os.makedirs(stage, exist_ok=True)
        for p in files:
            shutil.copy2(p, os.path.join(stage, os.path.basename(p)))
        out("v%d: НЕТ ДОСТУПА к %s (нужны права администратора)." % (ver, dst))
        out("     Комплект подготовлен здесь: %s" % stage)
        out("     Скопируйте каталог «KompasSpiral» в %s и повторите: "
            "python install.py %d" % (os.path.join(kpath, "Libs"), ver))
        return None

def activate_check():
    class GUID(ctypes.Structure):
        _fields_ = [("a", wt.DWORD), ("b", wt.WORD), ("c", wt.WORD),
                    ("d", wt.BYTE * 8)]
    def mkguid(s):
        s = s.strip("{}").replace("-", "")
        g = GUID()
        g.a = int(s[0:8], 16); g.b = int(s[8:12], 16); g.c = int(s[12:16], 16)
        for i in range(8):
            g.d[i] = int(s[16 + i * 2:18 + i * 2], 16)
        return g
    ole32 = ctypes.WinDLL("ole32")
    ole32.CoInitialize(None)
    unk = wt.LPVOID()
    h = ole32.CoCreateInstance(ctypes.byref(mkguid(CLS)), None, 23,
                               ctypes.byref(mkguid("{00000000-0000-0000-C000-000000000046}")),
                               ctypes.byref(unk)) & 0xFFFFFFFF
    ole32.CoUninitialize()
    return h

def kit_cfg_path(ver):
    return os.path.join(os.environ.get("APPDATA", ""), "ASCON", "KOMPAS-3D",
                        str(ver), "KOMPAS.kit.config")

def ensure_kit_entry(ver, rtw_path):
    """Строка <Application libType="lbt_rtw_ocx" .../> в KOMPAS.kit.config —
    штатный механизм загрузки приложений из Libs (как DimChain и др.)."""
    cfg = kit_cfg_path(ver)
    if not os.path.isfile(cfg):
        out("v%d: нет %s — строку загрузки добавите вручную при первом "
            "запуске КОМПАСа" % (ver, cfg))
        return
    txt = open(cfg, "rb").read().decode("utf-16")
    esc = rtw_path.replace("&", "&amp;")
    pat = re.compile(r'<Application\b[^>]*\bid="[^"]*"[^>]*>', re.I)
    row = ('<Application libType="lbt_rtw_ocx" path="%s" id="%s" '
           'libName="Спираль" displayName="Спираль" autostart="true"/>'
           % (esc, KIT_ID))
    for m in pat.finditer(txt):
        if m.group(0).lower().find('id="%s"' % KIT_ID.lower()) >= 0:
            if m.group(0) == row:
                out("v%d: запись %s в KOMPAS.kit.config корректная" % (ver, KIT_ID))
                return
            txt = txt[:m.start()] + row + txt[m.end():]
            out("v%d: запись %s в KOMPAS.kit.config ИСПРАВЛЕНА" % (ver, KIT_ID))
            break
    else:
        close = re.search(r'[ \t]*</Group>', txt)
        if not close:
            out("v%d: формат %s не распознан — добавьте строку вручную" % (ver, cfg))
            return
        txt = txt[:close.start()] + "\t\t\t" + row + "\n" + txt[close.start():]
        out("v%d: в KOMPAS.kit.config добавлена строка lbt_rtw_ocx -> %s" % (ver, rtw_path))
    if kompas_running():
        out("v%d: ВНИМАНИЕ: КОМПАС запущен — при закрытии он может "
            "перезаписать KOMPAS.kit.config; проверьте после перезапуска" % ver)
    try:
        shutil.copy2(cfg, cfg + ".spiral.bak")
    except OSError:
        pass
    with open(cfg, "wb") as f:
        f.write(txt.encode("utf-16"))

def remove_kit_entry(ver):
    cfg = kit_cfg_path(ver)
    if not os.path.isfile(cfg):
        return
    txt = open(cfg, "rb").read().decode("utf-16")
    pat = re.compile(r'\s*<Application\b[^>]*\bid="%s"[^>]*/>' % re.escape(KIT_ID), re.I)
    if not pat.search(txt):
        return
    txt = pat.sub("", txt, count=1)
    shutil.copy2(cfg, cfg + ".spiral.bak")
    with open(cfg, "wb") as f:
        f.write(txt.encode("utf-16"))
    out("v%d: строка %s из KOMPAS.kit.config удалена" % (ver, KIT_ID))

def kompas_running():
    try:
        r = subprocess.run(["tasklist", "/FI", "IMAGENAME eq KOMPAS.exe"],
                           capture_output=True)
        return b"KOMPAS.exe" in r.stdout.upper()
    except OSError:
        return False

def ensure_app_path(ver, path):
    cfg = os.path.join(os.environ.get("APPDATA", ""), "ASCON", "KOMPAS-3D",
                       str(ver), "UI_AppPaths.config")
    if not os.path.isfile(cfg):
        out("v%d: нет %s — запуск КОМПАСа один раз, затем повторить" % (ver, cfg))
        return
    data = open(cfg, "rb").read()
    bom = data.startswith(b"\xef\xbb\xbf")
    txt = data.decode("utf-8-sig", errors="replace")
    esc = path.replace("&", "&amp;")
    pat = re.compile(r'<App\s+id="%s"[^>]*/>' % re.escape(APP_ID))
    if pat.search(txt):
        old = pat.search(txt).group(0)
        m = re.search(r'path="([^"]*)"', old)
        if m and m.group(1) == esc:
            out("v%d: запись %s в UI_AppPaths.config корректная" % (ver, APP_ID))
            return
        txt = pat.sub(lambda _m: '<App id="%s" path="%s" />' % (APP_ID, esc), txt, count=1)
        out("v%d: запись %s ИСПРАВЛЕНА: %s -> %s" % (ver, APP_ID,
            m.group(1) if m else "?", path))
    else:
        add = '    <App id="%s" path="%s" />\r\n' % (APP_ID, esc)
        for close in ("</XmlRoot>", "</xmlroot>"):
            if close in txt:
                txt = txt.replace(close, add + close, 1)
                break
        else:
            out("v%d: формат %s не распознан — добавьте запись вручную" % (ver, cfg))
            return
        out("v%d: в UI_AppPaths.config добавлена запись %s -> %s" % (ver, APP_ID, path))
    if kompas_running():
        out("v%d: ВНИМАНИЕ: КОМПАС запущен — при закрытии он может "
            "перезаписать UI_AppPaths.config; проверьте после перезапуска" % ver)
    try:
        shutil.copy2(cfg, cfg + ".spiral.bak")
    except OSError:
        pass
    with open(cfg, "wb") as f:
        f.write(txt.encode("utf-8-sig" if bom else "utf-8"))

def remove_app_path(ver):
    cfg = os.path.join(os.environ.get("APPDATA", ""), "ASCON", "KOMPAS-3D",
                       str(ver), "UI_AppPaths.config")
    if not os.path.isfile(cfg):
        out("v%d: нет %s — запись убирать не нужно" % (ver, cfg))
        return
    data = open(cfg, "rb").read()
    bom = data.startswith(b"\xef\xbb\xbf")
    txt = data.decode("utf-8-sig", errors="replace")
    pat = re.compile(r'\s*<App\s+id="%s"[^>]*/>' % re.escape(APP_ID))
    if not pat.search(txt):
        out("v%d: записи %s в UI_AppPaths.config нет" % (ver, APP_ID))
        return
    txt = pat.sub("", txt, count=1)
    shutil.copy2(cfg, cfg + ".spiral.bak")
    with open(cfg, "wb") as f:
        f.write(txt.encode("utf-8-sig" if bom else "utf-8"))
    out("v%d: запись %s из UI_AppPaths.config удалена" % (ver, APP_ID))

def uninstall(kps):
    reg_py = os.path.join(HERE, "build", "register.py")
    for ver, kp in kps:
        for dst in (os.path.join(kp, "Libs", "KompasSpiral"),
                    os.path.join(os.environ.get("LOCALAPPDATA", ""),
                                 "KompasSpiral")):
            dll = os.path.join(dst, DLL_NAME)
            if os.path.isfile(dll) and os.path.isfile(reg_py):
                r = subprocess.run([sys.executable, reg_py, "--unregister", dll],
                                   capture_output=True, text=True)
                out(r.stdout.strip() or "v%d: COM-регистрация снята" % ver)
            if os.path.isdir(dst):
                try:
                    shutil.rmtree(dst)
                    out("v%d: каталог удалён: %s" % (ver, dst))
                except OSError as e:
                    out("v%d: каталог %s НЕ удалён (%s) — удалите вручную"
                        % (ver, dst, e))
        remove_app_path(ver)
        remove_kit_entry(ver)
    out("Готово. Перезапустите КОМПАС.")
    return 0

def main():
    args = list(sys.argv[1:])
    want_all = "--all" in args
    args = [a for a in args if a != "--all"]
    uninstalling = "--uninstall" in args
    args = [a for a in args if a != "--uninstall"]
    want = [int(a) for a in args]

    kps = find_kompas()
    if not kps:
        out("КОМПАС-3D не обнаружен (ни реестр, ни Program Files).")
        return 1
    out("Обнаружены КОМПАС: " + ", ".join("v%d (%s)" % (v, p) for v, p in kps))
    if want:
        kps = [(v, p) for v, p in kps if v in want]
    elif not want_all:
        kps = kps[-1:]

    if uninstalling:
        return uninstall(kps)

    main_, xml_, extra_, rtw_ = src_files()
    out("Комплект: %s%s + %d зависимых dll" % (DLL_NAME,
        " + KompasSpiral.rtw" if rtw_ else "", len(extra_) + 1))

    reg_py = os.path.join(HERE, "build", "register.py")
    ok = False
    for ver, kp in kps:
        files = (main_, xml_) + tuple(extra_) + ((rtw_,) if rtw_ else ())
        dst = install_one(ver, kp, files)
        if not dst:
            continue
        dll = os.path.join(dst, DLL_NAME)
        # для реестра приложений КОМПАСа указываем на rtw (если есть) —
        # он тонкий и грузит .NET-движок через COM
        rtw_dst = os.path.join(dst, "KompasSpiral.rtw")
        ensure_app_path(ver, rtw_dst if rtw_ else dll)
        if rtw_:
            ensure_kit_entry(ver, rtw_dst)
        if os.path.isfile(reg_py):
            r = subprocess.run([sys.executable, reg_py, dll],
                               capture_output=True, text=True)
            out(r.stdout.strip())
            if r.returncode:
                out("регистрация FAILED: " + (r.stderr or r.stdout).strip())
        h = activate_check()
        if h == 0:
            out("v%d: активация COM — OK. Перезапустите КОМПАС: меню "
                "«Приложения» появится команда «Спираль»." % ver)
            ok = True
        elif h == 0x80040154:
            out("v%d: REGDB_E_CLASSNOTREG — ключ CLSID не создан." % ver)
            out("     Запустите: python build\\register.py \"%s\"" % dll)
        else:
            out("v%d: активация FAILED HRESULT=0x%08X — пришлите ks_spiral_install.log"
                % (ver, h))
    return 0 if ok else 2

if __name__ == "__main__":
    rc = main()
    with open(os.path.join(HERE, "ks_spiral_install.log"), "w", encoding="utf-8") as f:
        f.write("\n".join(log_lines))
    print("\nЛог: %s" % os.path.join(HERE, "ks_spiral_install.log"))
    sys.exit(rc)
