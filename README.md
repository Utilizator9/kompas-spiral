# Спираль — приложение для КОМПАС-3D v22

Строит архимедову спираль на активном 2D чертеже: два способа задания
(витки+шаг или внутренний/внешний радиус+витки), центр — курсором или
координатами.

## Установка

0. Соберите проект (см. «Сборка») или возьмите KompasSpiral.dll из релиза.
   Interop-сборки ASCON в репозитории НЕ лежат (лицензия SDK) — возьмите их из
   ASCON SDK: `SDK\Samples\CSharp\...\Common\` (KompasAPI7.dll, Kompas6API5.dll,
   Kompas6Constants.dll, KAPITypes.dll) и `KompasLibrary.dll`.
1. Положить в одну папку: KompasSpiral.dll, KompasSpiral.xml, KompasLibrary.dll
   **и четыре interop-сборки ASCON** — они подгружаются во время работы.
2. Зарегистрировать COM-класс в HKCU (без администратора):

       python build\register.py C:\путь\к\KompasSpiral.dll

3. В `%APPDATA%\ASCON\KOMPAS-3D\22\UI_AppPaths.config` (UTF-8) добавить:

       <App id="APP_KompasSpiral" path="C:\путь\к\KompasSpiral.dll" />

4. В `%APPDATA%\ASCON\KOMPAS-3D\22\KOMPAS.kit.config` (UTF-16 LE с BOM) в секцию
   приложений добавить две строки:

       <Application libType="lbt_rtw_ocx" path="C:\путь\к\KompasSpiral.dll" id="APP_KompasSpiral" libName="Спираль" displayName="Спираль" autostart="true"/>
       <Application libType="lbt_ocx" ocxClassId="KompasSpiral.Library" id="KompasSpiral.Library" libName="Спираль" displayName="Спираль" autostart="true"/>

   (запись lbt_ocx обязательна — без неё КОМПАС приложение не загружает)

5. Перезапустить КОМПАС. Проверка: в `%TEMP%\ks_spiral.log` появятся строки
   FillLibraryMenu/InitLibrary.

## Сборка

Interop-сборки КОМПАСа ASCON (KompasAPI7.dll, Kompas6API5.dll, Kompas6Constants.dll,
KAPITypes.dll, KompasLibrary.dll) в репозитории нет — скопируйте их из SDK
(`SDK\Samples\CSharp\...\Common`) в `src\lib\` (кроме KompasLibrary.dll — он в `src\`)
перед сборкой:

    cd build
    build.bat          # csc .NET Framework 4 x64 /optimize+, /r на src\lib\*.dll

Результат: build\KompasSpiral.dll (FileVersion = номер версии, AssemblyVersion =
0.0.0.0 — под него зарегистрирован COM-класс). Для selftest-методов (TestBuild и
др.) нужна сборка с /debug (DEBUG): в релизе они не компилируются.

## Версии

- v1.2 — панель свойств КОМПАСа, группы/диапазоны/проверки
- v1.3 — единый NURBS-сплайн вместо отрезков, откат на отрезки при неудаче
- v1.4 — аудит: панель строит через SpiralEngine (одна геометрия), убран мёртвый
  код (memid-таблицы, неиспользуемые хелперы), selftests под DEBUG, /optimize+,
  FileVersion в сборке, сторонние interop-сборки удалены из репозитория

## Лицензия

PolyForm Noncommercial License 1.0.0, © 2026 Солодилов А.Н. — см. LICENSE.
https://github.com/Utilizator9
