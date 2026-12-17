# Спираль — приложение для КОМПАС-3D v22

Кнопка «Спираль» открывает **стандартную панель свойств КОМПАСа** (библиотечную,
через `IApplication.CreatePropertyManager`) — справа, как у системных команд.
В КОМПАСе появляется кнопка «Спираль» на панели инструментов и меню приложения.

Что умеет:
- два варианта задания параметров (выбор в списке «Вариант», поля переключаются):
  1. витки + шаг;
  2. внутренний радиус + внешний радиус + витки;
- направление: по часовой / против часовой;
- центр спирали: по позиции курсора на чертеже (чекбокс «центр по курсору»)
  либо вручную X/Y;
- кнопка Enter на панели строит спираль;
- меню «О приложении» (правообладатель, лицензия).

Спираль строится ЕДИНЫМ объектом — NURBS-сплайном (ksNurbs → ksNurbsPoint →
ksEndObj, порядок по SDK КОМПАС-3D v22): 48 узлов на виток, узлы лежат точно
на архимедовой спирали. Отдельного объекта «спираль» в 2D API нет; при
недоступности сплайна — откат на набор отрезков.

## Сборка

Interop-сборки КОМПАСа (KompasAPI7.dll, Kompas6API5.dll, Kompas6Constants.dll,
KAPITypes.dll) лежат в SDK (`SDK\Samples\CSharp\...\Common`) — положить их в
`src\lib\` перед сборкой:

    cd build
    build.bat          # csc .NET Framework 4 x64, /r на src\lib\*.dll

Результат: build\KompasSpiral.dll + копии interop-сборок.

## Установка

1. Положить файлы в одну папку: KompasSpiral.dll, KompasLibrary.dll,
   KompasSpiral.xml **и четыре interop-сборки** (KAPITypes.dll, Kompas6API5.dll,
   Kompas6Constants.dll, KompasAPI7.dll) — они подгружаются во время работы.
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

## Лицензия

PolyForm Noncommercial License 1.0.0, © 2026 Солодилов А.Н. — см. LICENSE.
https://github.com/Utilizator9
