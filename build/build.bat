@echo off
rem Сборка приложения «Спираль» для КОМПАС-3D (x64, .NET Framework).
rem Работает с КОМПАС-3D v22 и новее.
rem Interop-сборки КОМПАСа НЕ хранятся в репозитории (лицензия): они
rem генерируются здесь из TLB установленной версии КОМПАС-SDK
rem (берётся самая свежая KOMPAS-3D vXX). Чужих бинаров в репозитории нет.
cd /d "%~dp0"

rem --- самая свежая установленная KOMPAS-3D (v22, v23, ...) ---
set SDKLIB=
for /d %%D in ("C:\Program Files\ASCON\KOMPAS-3D v*") do if exist "%%D\SDK\lib\kAPI7.tlb" set SDKLIB=%%D\SDK\lib
if not defined SDKLIB echo ОШИБКА: не найден КОМПАС-SDK \(KOMPAS-3D v*\SDK\lib\kAPI7.tlb). Выход. & exit /b 2
echo SDK: %SDKLIB%

set TLBIMP=C:\Program Files (x86)\Microsoft SDKs\Windows\v10.0A\bin\NETFX 4.8 Tools\x64\TlbImp.exe
if not exist "%TLBIMP%" echo ОШИБКА: не найден TlbImp.exe (.NET SDK). Выход. & exit /b 2

rem --- interop-сборки из TLB установленного КОМПАС-SDK ---
if not exist interop mkdir interop
"%TLBIMP%" /out:interop\Kompas6API5.dll     /namespace:Kompas6API5     "%SDKLIB%\kAPI5.tlb"         >nul
"%TLBIMP%" /out:interop\KompasAPI7.dll      /namespace:KompasAPI7      "%SDKLIB%\kAPI7.tlb"         >nul
"%TLBIMP%" /out:interop\Kompas6Constants.dll /namespace:Kompas6Constants "%SDKLIB%\ksConstants.tlb" >nul
"%TLBIMP%" /out:interop\KAPITypes.dll       /namespace:KAPITypes       "%SDKLIB%\kAPI2D5COM.tlb"    >nul
"%TLBIMP%" /out:interop\KompasLibrary.dll   /namespace:KompasLibrary   "%SDKLIB%\KompasLibrary.tlb" >nul
if not exist interop\KompasAPI7.dll echo ОШИБКА: tlbimp не отработал. Выход. & exit /b 1

C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /codepage:65001 /optimize+ /target:library /platform:x64 /out:KompasSpiral.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:interop\KompasLibrary.dll /r:interop\Kompas6API5.dll /r:interop\KompasAPI7.dll /r:interop\Kompas6Constants.dll /r:interop\KAPITypes.dll ..\src\AssemblyInfo.cs ..\src\Library.cs ..\src\SpiralEngine.cs ..\src\PropPanel.cs ..\src\Disp.cs
if errorlevel 1 exit /b 1
copy /y ..\src\KompasSpiral.xml . >nul
echo BUILD_OK: build\KompasSpiral.dll
echo Установка: python install.py   (сам найдёт установленную версию КОМПАСа)
echo Или только регистрация: python build\register.py build\KompasSpiral.dll
