# COM-registration of KompasSpiral.dll (+ section Kompas_Library).
# Unprivileged path: HKCU\Software\Classes. KOMPAS-3D v22 and later accepts
# this (the path does not depend on the KOMPAS version). If the script runs
# elevated, HKLM is written too - then an KOMPAS started as administrator
# also sees the class (0x80040154 otherwise).
#
#   python register.py [path to KompasSpiral.dll]   - register
#   python register.py --unregister                 - remove HKCU+HKLM keys
# Default path: ..\build\KompasSpiral.dll relative to this file.
# Keys are written to the 64-bit registry view explicitly (KEY_WOW64_64KEY),
# so a 32-bit Python does not bury them under WOW6432Node.
import os
import sys
import winreg

GUID = "{9F4C1D77-52B8-4C6A-9E3D-4B7A2C8E55A1}"
PROGID = "KompasSpiral.Library"
ASM = "KompasSpiral, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null"
CLASS = "KompasSpiral.Library"

FLAGS = winreg.KEY_WOW64_64KEY | winreg.KEY_ALL_ACCESS
BASE = r"Software\Classes"


def unregister():
    errors = 0
    for root in (winreg.HKEY_CURRENT_USER, winreg.HKEY_LOCAL_MACHINE):
        for path in (PROGID + "\\CLSID",
                     r"CLSID\%s\InprocServer32\0.0.0.0" % GUID,
                     r"CLSID\%s\InprocServer32" % GUID,
                     r"CLSID\%s\ProgId" % GUID,
                     r"CLSID\%s\Implemented Categories\{62C8FE65-4EBB-45E7-B440-6E39B2CDBF29}" % GUID,
                     # сам каталог Implemented Categories тоже надо снимать,
                     # иначе CLSID не удаляется (остались дочерние ключи)
                     r"CLSID\%s\Implemented Categories" % GUID,
                     r"CLSID\%s\Kompas_Library" % GUID,
                     r"CLSID\%s" % GUID,
                     PROGID):
            try:
                winreg.DeleteKey(root, BASE + "\\" + path)
            except OSError:
                pass
    # verify nothing is left
    for root in (winreg.HKEY_CURRENT_USER, winreg.HKEY_LOCAL_MACHINE):
        try:
            winreg.OpenKey(root, BASE + "\\CLSID\\" + GUID, 0,
                           winreg.KEY_WOW64_64KEY | winreg.KEY_READ)
            print("STILL PRESENT in registry: CLSID %s" % GUID)
            errors += 1
        except OSError:
            pass
    print("registration removed" if errors == 0 else "removed with errors")
    return 0 if errors == 0 else 1


args = [a for a in sys.argv[1:]]
if args and args[0].lower() == "--unregister":
    sys.exit(unregister())

DLL = args[0] if args else os.path.join(
    os.path.dirname(os.path.abspath(__file__)), "..", "build", "KompasSpiral.dll")
DLL = os.path.abspath(DLL)
if not os.path.exists(DLL):
    sys.exit("DLL not found: " + DLL)
# The assembly name must be KompasSpiral - checked by file name.
if os.path.basename(DLL) != "KompasSpiral.dll":
    sys.exit("The file must be named KompasSpiral.dll (assembly name = /out)")


def write_hive(root):
    def mk(path):
        return winreg.CreateKeyEx(root, BASE + "\\" + path, 0, FLAGS)

    k = mk(PROGID)
    winreg.SetValueEx(k, None, 0, winreg.REG_SZ, PROGID)
    winreg.CloseKey(k)
    winreg.SetValueEx(mk(PROGID + "\\CLSID"), None, 0, winreg.REG_SZ, GUID)

    c = mk("CLSID\\" + GUID)
    winreg.SetValueEx(c, None, 0, winreg.REG_SZ, PROGID)
    ips = winreg.CreateKeyEx(c, "InprocServer32", 0, FLAGS)
    winreg.SetValueEx(ips, None, 0, winreg.REG_SZ, "mscoree.dll")
    winreg.SetValueEx(ips, "ThreadingModel", 0, winreg.REG_SZ, "Both")
    winreg.SetValueEx(ips, "Class", 0, winreg.REG_SZ, CLASS)
    winreg.SetValueEx(ips, "Assembly", 0, winreg.REG_SZ, ASM)
    winreg.SetValueEx(ips, "RuntimeVersion", 0, winreg.REG_SZ, "v4.0.30319")
    winreg.SetValueEx(ips, "CodeBase", 0, winreg.REG_SZ, "file:///" + DLL.replace("\\", "/"))
    v = winreg.CreateKeyEx(ips, "0.0.0.0", 0, FLAGS)
    winreg.SetValueEx(v, "Class", 0, winreg.REG_SZ, CLASS)
    winreg.SetValueEx(v, "Assembly", 0, winreg.REG_SZ, ASM)
    winreg.SetValueEx(v, "RuntimeVersion", 0, winreg.REG_SZ, "v4.0.30319")
    winreg.SetValueEx(v, "CodeBase", 0, winreg.REG_SZ, "file:///" + DLL.replace("\\", "/"))
    winreg.CloseKey(v); winreg.CloseKey(ips)
    winreg.SetValueEx(mk("CLSID\\" + GUID + "\\ProgId"), None, 0, winreg.REG_SZ, PROGID)
    winreg.CreateKeyEx(c, "Implemented Categories\\{62C8FE65-4EBB-45E7-B440-6E39B2CDBF29}",
                       0, FLAGS)
    winreg.CreateKeyEx(c, "Kompas_Library", 0, FLAGS)  # "I am a KOMPAS application"
    winreg.CloseKey(c)


def verify(root):
    a = winreg.OpenKey(root, BASE + "\\CLSID\\" + GUID, 0,
                       winreg.KEY_WOW64_64KEY | winreg.KEY_READ)
    winreg.OpenKey(a, "Kompas_Library")
    b = winreg.OpenKey(a, "InprocServer32")
    code = winreg.QueryValueEx(b, "CodeBase")[0]
    a.Close()
    return code


done = []
try:
    write_hive(winreg.HKEY_CURRENT_USER)
    done.append("HKCU")
except OSError as e:
    sys.exit("HKCU write failed: %s" % e)
try:
    write_hive(winreg.HKEY_LOCAL_MACHINE)
    done.append("HKLM (elevated: KOMPAS as administrator also sees the class)")
except OSError:
    print("HKLM not written (no admin rights) - HKCU only. If KOMPAS runs as "
          "administrator, run this script once from an elevated console, "
          "otherwise activation gives 0x80040154.")

print("CodeBase =", verify(winreg.HKEY_CURRENT_USER))
print("%s registration OK" % " + ".join(done))
