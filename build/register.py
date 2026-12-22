# Per-user COM-registration of KompasSpiral.dll (+ section Kompas_Library).
# Without administrator privileges: HKCU\Software\Classes. KOMPAS-3D v22 and later
# accepts this (the path does not depend on the KOMPAS version).
#
#   python register.py [path to KompasSpiral.dll]   - register
#   python register.py --unregister                 - remove HKCU keys
# Default path: ..\build\KompasSpiral.dll relative to this file.
import os
import sys
import winreg

GUID = "{9F4C1D77-52B8-4C6A-9E3D-4B7A2C8E55A1}"
PROGID = "KompasSpiral.Library"
ASM = "KompasSpiral, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null"
CLASS = "KompasSpiral.Library"

ROOTK = winreg.HKEY_CURRENT_USER
BASE = r"Software\Classes"


def unregister():
    errors = 0
    # ProgId -> CLSID
    try:
        winreg.DeleteKey(ROOTK, BASE + "\\" + PROGID + "\\CLSID")
    except OSError:
        pass
    # versioned InprocServer32 subkey first
    try:
        winreg.DeleteKey(ROOTK,
                         BASE + r"\CLSID\%s\InprocServer32\0.0.0.0" % GUID)
    except OSError:
        pass
    for sub in ("InprocServer32", "ProgId",
                r"Implemented Categories\{62C8FE65-4EBB-45E7-B440-6E39B2CDBF29}",
                "Kompas_Library"):
        try:
            winreg.DeleteKey(ROOTK, BASE + r"\CLSID\%s\%s" % (GUID, sub))
        except OSError:
            pass
    try:
        winreg.DeleteKey(ROOTK, BASE + r"\CLSID\%s" % GUID)
    except OSError as e:
        errors += 1
        print("CLSID: %s" % e)
    try:
        winreg.DeleteKey(ROOTK, BASE + "\\" + PROGID)
    except OSError as e:
        errors += 1
        print("ProgId: %s" % e)
    print("HKCU registration removed" if errors == 0 else "removed with errors")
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


def mk(path):
    return winreg.CreateKey(ROOTK, BASE + "\\" + path)


k = mk(PROGID)
winreg.SetValueEx(k, None, 0, winreg.REG_SZ, PROGID)
winreg.CloseKey(k)
winreg.SetValueEx(mk(PROGID + "\\CLSID"), None, 0, winreg.REG_SZ, GUID)

c = mk("CLSID\\" + GUID)
winreg.SetValueEx(c, None, 0, winreg.REG_SZ, PROGID)
ips = winreg.CreateKey(c, "InprocServer32")
winreg.SetValueEx(ips, None, 0, winreg.REG_SZ, "mscoree.dll")
winreg.SetValueEx(ips, "ThreadingModel", 0, winreg.REG_SZ, "Both")
winreg.SetValueEx(ips, "Class", 0, winreg.REG_SZ, CLASS)
winreg.SetValueEx(ips, "Assembly", 0, winreg.REG_SZ, ASM)
winreg.SetValueEx(ips, "RuntimeVersion", 0, winreg.REG_SZ, "v4.0.30319")
winreg.SetValueEx(ips, "CodeBase", 0, winreg.REG_SZ, "file:///" + DLL.replace("\\", "/"))
v = winreg.CreateKey(ips, "0.0.0.0")
winreg.SetValueEx(v, "Class", 0, winreg.REG_SZ, CLASS)
winreg.SetValueEx(v, "Assembly", 0, winreg.REG_SZ, ASM)
winreg.SetValueEx(v, "RuntimeVersion", 0, winreg.REG_SZ, "v4.0.30319")
winreg.SetValueEx(v, "CodeBase", 0, winreg.REG_SZ, "file:///" + DLL.replace("\\", "/"))
winreg.CloseKey(v); winreg.CloseKey(ips)
winreg.SetValueEx(mk("CLSID\\" + GUID + "\\ProgId"), None, 0, winreg.REG_SZ, PROGID)
winreg.CreateKey(c, "Implemented Categories\\{62C8FE65-4EBB-45E7-B440-6E39B2CDBF29}")
winreg.CreateKey(c, "Kompas_Library")   # <-- "I am a KOMPAS application" marker
winreg.CloseKey(c)

a = winreg.OpenKey(ROOTK, BASE + "\\CLSID\\" + GUID)
winreg.OpenKey(a, "Kompas_Library")
b = winreg.OpenKey(a, "InprocServer32")
print("CodeBase =", winreg.QueryValueEx(b, "CodeBase")[0])
print("HKCU registration OK")
