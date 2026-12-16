@echo off
rem Сборка приложения «Спираль» для КОМПАС-3D v22 (x64, .NET Framework).
rem KompasAPI7/Kompas6API5/Kompas6Constants/KAPITypes — официальные interop-сборки
rem из SDK (SDK\Samples\Common); их надо класть в src\lib и в deploy рядом с dll.
cd /d "%~dp0"
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /codepage:65001 /target:library /platform:x64 /out:KompasSpiral.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:../src/KompasLibrary.dll /r:../src/lib/Kompas6API5.dll /r:../src/lib/KompasAPI7.dll /r:../src/lib/Kompas6Constants.dll /r:../src/lib/KAPITypes.dll ..\src\Library.cs ..\src\SpiralEngine.cs ..\src\PropPanel.cs ..\src\Disp.cs ..\src\interop_memids.cs
if errorlevel 1 exit /b 1
copy /y ..\src\KompasLibrary.dll . >nul
copy /y ..\src\lib\KAPITypes.dll . >nul
copy /y ..\src\lib\Kompas6API5.dll . >nul
copy /y ..\src\lib\Kompas6Constants.dll . >nul
copy /y ..\src\lib\KompasAPI7.dll . >nul
copy /y ..\src\KompasSpiral.xml . >nul
echo BUILD_OK: build\KompasSpiral.dll
echo Регистрация: python build\register.py build\KompasSpiral.dll
