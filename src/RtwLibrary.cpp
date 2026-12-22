// KompasSpiral.rtw — нативная библиотека КОМПАС (формат .rtw, DLL-тип).
// Оформлена по SDK: LIBRARYENTRY (+ LibInterfaceNotifyEntry, LIBRARYID,
// LIBRARYNAME/W, LibIsOnApplication7) — см. «Функции оформления библиотек».
// Роль: тонкая загрузка — при команде создаёт в процессе КОМПАСа наш .NET
// движок (CLSID KompasSpiral.Library) и вызывает его метод RunCommand,
// передавая IDispatch приложения. Сама спираль живёт в C#.
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <shtypes.h>
#include <objbase.h>
#include <oaidl.h>
#include <stdio.h>
#include <string.h>

// CLSID KompasSpiral.Library = {9F4C1D77-52B8-4C6A-9E3D-4B7A2C8E55A1}
static const CLSID CLSID_SPIRAL =
    { 0x9F4C1D77, 0x52B8, 0x4C6A,
      { 0x9E, 0x3D, 0x4B, 0x7A, 0x2C, 0x8E, 0x55, 0xA1 } };

static IDispatch* g_app = nullptr;   // KompasObject (API5) из LibInterfaceNotifyEntry

static void LogIt(const char* s)
{
    char tmp[MAX_PATH];
    if (!GetTempPathA(MAX_PATH, tmp)) return;
    strcat_s(tmp, "ks_spiral_rtw.log");
    HANDLE h = CreateFileA(tmp, FILE_APPEND_DATA, FILE_SHARE_READ | FILE_SHARE_WRITE,
        NULL, OPEN_ALWAYS, FILE_ATTRIBUTE_NORMAL, NULL);
    if (h == INVALID_HANDLE_VALUE) return;
    SetFilePointer(h, 0, NULL, FILE_END);
    SYSTEMTIME st; GetLocalTime(&st);
    char line[512];
    sprintf_s(line, "%02d:%02d:%02d.%03d  rtw: %s\r\n",
        st.wHour, st.wMinute, st.wSecond, st.wMilliseconds, s);
    DWORD wr; WriteFile(h, line, (DWORD)strlen(line), &wr, NULL);
    CloseHandle(h);
}

// ---------- функции оформления библиотеки типа DLL (SDK) ----------

extern "C" __declspec(dllexport) unsigned int WINAPI LIBRARYID()
{
    return 2;   // id библиотеки (у «Поиска текста» — 1; не пересекаются)
}

extern "C" __declspec(dllexport) const char* WINAPI LIBRARYNAME()
{
    return "Spiral";
}

extern "C" __declspec(dllexport) const wchar_t* WINAPI LIBRARYNAMEW()
{
    return L"\x0421\x043f\x0438\x0440\x0430\x043b\x044c"; // «Спираль»
}

// Ложь => КОМПАС передаёт нам API5 KompasObject (наш движок стыкуется с него).
extern "C" __declspec(dllexport) BOOL WINAPI LibIsOnApplication7()
{
    return FALSE;
}

extern "C" __declspec(dllexport) int WINAPI LibInterfaceNotifyEntry(IDispatch* application)
{
    LogIt("LibInterfaceNotifyEntry");
    if (g_app) g_app->Release();
    g_app = application;
    if (g_app) g_app->AddRef();
    return 0;
}

// ---------- точка входа команд ----------
// comm 1 — панель спирали, comm 2 — «О приложении» (обе — в .NET).

extern "C" __declspec(dllexport) void WINAPI LIBRARYENTRY(unsigned int comm)
{
    char buf[96];
    sprintf_s(buf, "LIBRARYENTRY comm=%u app=%p", comm, (void*)g_app);
    LogIt(buf);

    if (comm != 1 && comm != 2) return;

    HRESULT hrInit = CoInitializeEx(NULL, COINIT_APARTMENTTHREADED);

    IDispatch* lib = nullptr;
    HRESULT hr = CoCreateInstance(CLSID_SPIRAL, NULL, CLSCTX_INPROC_SERVER,
                                  IID_IDispatch, (void**)&lib);
    sprintf_s(buf, "CoCreateInstance hr=0x%08X lib=%p", (unsigned)hr, (void*)lib);
    LogIt(buf);
    if (FAILED(hr) || !lib)
    {
        wchar_t msg[256];
        wsprintfW(msg,
            L"\x041d\x0435 \x0443\x0434\x0430\x043b\x043e\x0441\x044c "
            L"\x0437\x0430\x0433\x0440\x0443\x0437\x0438\x0442\x044c "
            L"\x0434\x0432\x0438\x0436\x043e\x043a \x0421\x043f\x0438\x0440\x0430\x043b\x0438 "
            L"(HRESULT 0x%08X).\r\n"
            L"\x041f\x0440\x043e\x0432\x0435\x0440\x044c\x0442\x0435 "
            L"\x0440\x0435\x0433\x0438\x0441\x0442\x0440\x0430\x0446\x0438\x044e: "
            L"python register.py <\x043f\x0443\x0442\x044c "
            L"\x043a KompasSpiral.dll>",
            (unsigned)hr);
        MessageBoxW(NULL, msg, L"\x0421\x043f\x0438\x0440\x0430\x043b\x044c",
                    MB_OK | MB_ICONERROR);
        if (SUCCEEDED(hrInit)) CoUninitialize();
        return;
    }

    DISPID id = 0;
    OLECHAR* name = L"RunCommand";
    hr = lib->GetIDsOfNames(IID_NULL, &name, 1, LOCALE_USER_DEFAULT, &id);
    sprintf_s(buf, "GetIDsOfNames RunCommand hr=0x%08X", (unsigned)hr);
    LogIt(buf);
    if (SUCCEEDED(hr))
    {
        // порядок аргументов IDispatch — обратный: [cmd, kompas]
        VARIANT args[2];
        VariantInit(&args[0]);
        VariantInit(&args[1]);
        args[0].vt = VT_I4;
        args[0].lVal = (LONG)comm;
        args[1].vt = VT_DISPATCH;
        args[1].pdispVal = g_app;      // может быть NULL — движок сам найдёт КОМПАС
        DISPPARAMS dp; dp.rgvarg = args; dp.rgdispidNamedArgs = NULL;
        dp.cArgs = 2; dp.cNamedArgs = 0;
        VARIANT res; VariantInit(&res);
        EXCEPINFO ei; memset(&ei, 0, sizeof(ei));
        unsigned int sc = 0;
        hr = lib->Invoke(id, IID_NULL, LOCALE_USER_DEFAULT, DISPATCH_METHOD,
                         &dp, &res, &ei, &sc);
        sprintf_s(buf, "RunCommand invoke hr=0x%08X", (unsigned)hr);
        LogIt(buf);
        VariantClear(&res);
    }
    lib->Release();
    if (SUCCEEDED(hrInit)) CoUninitialize();
}

BOOL WINAPI DllMain(HINSTANCE h, DWORD reason, LPVOID)
{
    if (reason == DLL_PROCESS_ATTACH) DisableThreadLibraryCalls(h);
    return TRUE;
}
