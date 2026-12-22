@echo off
rem Сборка приложения «Спираль» для КОМПАС-3D v22 (x64, .NET Framework).
rem Interop-сборки КОМПАСа (KompasAPI7/Kompas6API5/Kompas6Constants/KAPITypes)
rem и KompasLibrary.dll берутся из ASCON SDK (SDK\Samples\CSharp\...\Common) —
rem в репозитории их НЕТ (лицензия). Положить в src\lib и src\ перед сборкой.
cd /d "%~dp0"
if not exist ..\src\lib\KompasAPI7.dll (
  echo ОШИБКА: нет interop-сборок в src\lib ^(возьмите из ASCON SDK^). Выход.
  exit /b 2
)
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /codepage:65001 /optimize+ /target:library /platform:x64 /out:KompasSpiral.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:../src/KompasLibrary.dll /r:../src/lib/Kompas6API5.dll /r:../src/lib/KompasAPI7.dll /r:../src/lib/Kompas6Constants.dll /r:../src/lib/KAPITypes.dll ..\src\AssemblyInfo.cs ..\src\Library.cs ..\src\SpiralEngine.cs ..\src\PropPanel.cs ..\src\Disp.cs
if errorlevel 1 exit /b 1
copy /y ..\src\KompasSpiral.xml . >nul
echo BUILD_OK: build\KompasSpiral.dll
echo Регистрация: python build\register.py build\KompasSpiral.dll
