@echo off
rem Сборка приложения «Спираль» для КОМПАС-3D v22 (x64, .NET Framework).
cd /d "%~dp0"
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /codepage:65001 /target:library /platform:x64 /out:KompasSpiral.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:../src/KompasLibrary.dll ..\src\Library.cs ..\src\SpiralEngine.cs ..\src\SpiralForm.cs ..\src\Disp.cs ..\src\interop_memids.cs
if errorlevel 1 exit /b 1
copy /y ..\src\KompasLibrary.dll . >nul
copy /y ..\src\KompasSpiral.xml . >nul
echo BUILD_OK: build\KompasSpiral.dll
echo Регистрация: python build\register.py build\KompasSpiral.dll
