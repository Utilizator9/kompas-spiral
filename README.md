# Спираль — приложение для КОМПАС-3D

Строит архимедову спираль на активном 2D чертеже: три способа задания
(витки+шаг, радиусы+витки, витки+длина), многостартовые (n заходов) и
параболические (переменный шаг) спирали, центр — курсором или координатами,
предпросмотр числа узлов и длины. Параметры последнего сеанса запоминаются.

Работает с КОМПАС-3D v22 и новее (API5/API7 interop из SDK соответствующей
версии; сборка — .NET Framework 4 x64).

## Установка

0. Соберите проект (см. «Сборка») или возьмите KompasSpiral.dll из релиза.
   Interop-сборки ASCON в репозитории НЕ лежат (лицензия SDK) — возьмите их из
   ASCON SDK вашей версии КОМПАСа: `SDK\Samples\CSharp\...\Common\`
   (KompasAPI7.dll, Kompas6API5.dll, Kompas6Constants.dll, KAPITypes.dll)
   и `KompasLibrary.dll`.
1. Положить в одну папку: KompasSpiral.dll, KompasSpiral.xml, KompasLibrary.dll
   **и четыре interop-сборки ASCON** — они подгружаются во время работы.
2. Зарегистрировать COM-класс в HKCU (без администратора):

       python build\register.py C:\путь\к\KompasSpiral.dll
       # снять регистрацию: python build\register.py --unregister

3. В каталоге пользовательских настроек КОМПАСа
   `%APPDATA%\ASCON\KOMPAS-3D\<версия>\` (например `22`, `23`, …) в файле
   `UI_AppPaths.config` (UTF-8) добавить:

       <App id="APP_KompasSpiral" path="C:\путь\к\KompasSpiral.dll" />

4. Там же в `KOMPAS.kit.config` (UTF-16 LE с BOM) в секцию приложений
   добавить две строки:

       <Application libType="lbt_rtw_ocx" path="C:\путь\к\KompasSpiral.dll" id="APP_KompasSpiral" libName="Спираль" displayName="Спираль" autostart="true"/>
       <Application libType="lbt_ocx" ocxClassId="KompasSpiral.Library" id="KompasSpiral.Library" libName="Спираль" displayName="Спираль" autostart="true"/>

   (запись lbt_ocx обязательна — без неё КОМПАС приложение не загружает)

5. Перезапустить КОМПАС. Проверка: в `%TEMP%\ks_spiral.log` появятся строки
   FillLibraryMenu/InitLibrary с версией сборки.

## Использование

Меню «Спираль» на панели инструментов КОМПАСа → «Построить спираль…».
Варианты геометрии: **витки + шаг**, **радиусы + витки**, **витки + длина**
(радиальный рост, шаг вычисляется сам). Дополнительно: число заходов (1–12,
поворот на 360/n), переменный шаг (параболическая r = r0 + b·φ²), направление
намотки, центр по курсору или координатам. Поле «Предпросмотр» показывает
приблизительные число узлов и длину до построения. Построение — единым
NURBS-сплайном; при неудаче автоматический откат на отрезки.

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

CI на GitHub нет сознательно: сборка требует проприетарные interop-сборки ASCON
SDK, которые не могут лежать в публичном репозитории.

## Версии

- v1.2 — панель свойств КОМПАСа, группы/диапазоны/проверки
- v1.3 — единый NURBS-сплайн вместо отрезков, откат на отрезки при неудаче
- v1.4 — аудит: панель строит через SpiralEngine (одна геометрия), убран мёртвый
  код (memid-таблицы, неиспользуемые хелперы), selftests под DEBUG, /optimize+,
  FileVersion в сборке, сторонние interop-сборки удалены из репозитория
- v1.6 — сборка сама генерирует interop из TLB установленного SDK
  (tlbimp), установка `python install.py` — сама находит установленную версию КОМПАСа
- v1.5 — третья схема «витки + длина», многостартовые (до 12 заходов) и
  параболические спирали, предпросмотр узлов/длины, запоминание параметров
  сеанса (HKCU), версия в заголовке панели и «О приложении»,
  register.py: --unregister и исправленный путь по умолчанию,
  поддержка установки на КОМПАС-3D v22 и новее

## Лицензия

PolyForm Noncommercial License 1.0.0, © 2026 Солодилов А.Н. — см. LICENSE.
https://github.com/Utilizator9/kompas-spiral
