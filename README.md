# Спираль — приложение для КОМПАС-3D v22

Панель «Спираль»: строит спираль Архимеда в активном 2D-чертеже КОМПАСа.
В КОМПАСе появляется кнопка «Спираль» на панели инструментов и меню приложения.

Что умеет:
- два варианта задания параметров (выбор в списке):
  1. витки + шаг;
  2. внутренний радиус + внешний радиус + витки;
- направление: по часовой / против часовой;
- центр спирали: по позиции курсора на чертеже (поле «Центр» обновляется, когда
  водите мышью по чертежу) либо вручную X/Y;
- окно панели прижимается к правому краю окна КОМПАСа;
- меню «О приложении» (правообладатель, лицензия).

Спираль строится полилинией из посчитанных отрезков (ksLineSeg) — в 2D API
КОМПАС-3D v22 отдельного объекта «спираль» нет, поэтому это штатный путь.

## Сборка

    cd build
    build.bat          # csc .NET Framework 4 x64, нужен ../src/KompasLibrary.dll

Результат: build\KompasSpiral.dll.

## Установка

1. Положить файлы в любую папку: KompasSpiral.dll, KompasLibrary.dll, KompasSpiral.xml.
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
