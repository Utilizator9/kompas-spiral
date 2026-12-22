// Стандартная панель свойств КОМПАСа (библиотечная) для «Спирали».
// Официальный путь: IApplication.CreatePropertyManager(true) — см. пример
// АСКОН SDK\Samples\CSharp\Automation\Step12.
// Параметры последнего сеанса сохраняются в HKCU\Software\KompasSpiral.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using Kompas6API5;
using KompasAPI7;
using Kompas6Constants;

namespace KompasSpiral
{
    public class PropPanel : ksPropertyManagerNotify
    {
        // Id элементов управления
        const int ID_SCHEME = 1001, ID_TURNS = 1002, ID_STEP = 1003, ID_RIN = 1004,
                  ID_ROUT = 1005, ID_TURNS2 = 1006, ID_DIR = 1007, ID_X = 1008,
                  ID_Y = 1009, ID_CUR = 1010, ID_LEN = 1011, ID_STARTS = 1012,
                  ID_PAR = 1013, ID_INFO = 1014, ID_W = 1015, ID_TIN = 1016,
                  ID_TOUT = 1017, ID_THIN = 1018, ID_PREV = 1019, ID_END = 1020;

        static PropPanel inst;

        public static PropPanel Inst { get { return inst; } }

        IPropertyManager pm;
        IPropertyControl cScheme, cTurns, cStep, cRin, cRout, cTurns2, cDir, cX, cY,
                         cCur, cLen, cStarts, cPar, cInfo, cW, cTin, cTout,
                         cThin, cPrev, cEnd;
        int cookie;
        // ссылки на объекты эскиза в чертеже (для удаления/перерисовки)
        readonly List<int> previewRefs = new List<int>();

        public static bool Show(object app7)
        {
            try
            {
                if (inst != null && inst.pm != null)
                {
                    inst.pm.Visible = true;
                    return true;
                }
                inst = new PropPanel();
                inst.Create(app7);
                return true;
            }
            catch (Exception ex)
            {
                Library.Log("panel failed: " + ex.Message);
                inst = null;
                return false;
            }
        }

        void Create(object app7)
        {
            IApplication app = app7 as IApplication;
            if (app == null && app7 != null)
            {
                // получили API5-объект — берем API7 через ksGetApplication7
                try
                {
                    KompasObject k5 = (KompasObject)app7;
                    object o7 = k5.ksGetApplication7();
                    app = o7 as IApplication;
                }
                catch (Exception) { }
            }
            if (app == null)
                throw new Exception("нет IApplication (ни API7, ни через ksGetApplication7)");

            pm = app.CreatePropertyManager(true);   // библиотечная панель
            pm.Layout = PropertyManagerLayout.pmAlignRight;  // стандартная панель справа
            pm.Caption = "Спираль " + Library.BuildVersion();
            pm.SetGabaritRect(20, 120, 340, 760);
            pm.SpecToolbar = SpecPropertyToolBarEnum.pnEnterEscHelp;  // Ввод/Выход/Справка

            PropertyTab tab = pm.PropertyTabs.Add("Спираль");
            IPropertyControls pc = tab.PropertyControls;

            IPropertyControl g1 = pc.Add(ControlTypeEnum.ksControlGroupBegin);
            g1.Name = "Параметры";

            cScheme = pc.Add(ControlTypeEnum.ksControlListStr);
            cScheme.Id = ID_SCHEME; cScheme.Name = "Вариант";
            cScheme.Hint = "Как задавать геометрию спирали";
            IPropertyList ls = cScheme as IPropertyList;
            ls.ClearList();
            ls.Add("витки + шаг");
            ls.Add("радиусы + витки");
            ls.Add("витки + длина");
            ls.Add("логарифмическая (r1..r2)");
            ls.SetCurrentByIndex(0);

            cTurns = pc.Add(ControlTypeEnum.ksControlEditInt);
            cTurns.Id = ID_TURNS; cTurns.Name = "Витки"; cTurns.Value = 3;
            SetRange(cTurns, 1, 1000);

            cStep = pc.Add(ControlTypeEnum.ksControlEditReal);
            cStep.Id = ID_STEP; cStep.Name = "Шаг, мм"; cStep.Value = 5.0;
            SetRange(cStep, 0.01, 10000);

            cLen = pc.Add(ControlTypeEnum.ksControlEditReal);
            cLen.Id = ID_LEN; cLen.Name = "Длина, мм"; cLen.Value = 50.0;
            cLen.Hint = "Радиальный рост спирали от центра до края";
            SetRange(cLen, 0.01, 100000);

            cRin = pc.Add(ControlTypeEnum.ksControlEditReal);
            cRin.Id = ID_RIN; cRin.Name = "R внутр., мм"; cRin.Value = 5.0;
            SetRange(cRin, 0, 100000);

            cRout = pc.Add(ControlTypeEnum.ksControlEditReal);
            cRout.Id = ID_ROUT; cRout.Name = "R внешн., мм"; cRout.Value = 40.0;
            SetRange(cRout, 0.01, 100000);

            cTurns2 = pc.Add(ControlTypeEnum.ksControlEditInt);
            cTurns2.Id = ID_TURNS2; cTurns2.Name = "Витки"; cTurns2.Value = 4;
            SetRange(cTurns2, 1, 1000);

            cStarts = pc.Add(ControlTypeEnum.ksControlEditInt);
            cStarts.Id = ID_STARTS; cStarts.Name = "Заходов"; cStarts.Value = 1;
            cStarts.Hint = "n одинаковых спиралей, повёрнутых на 360/n градусов";
            SetRange(cStarts, 1, 12);

            cPar = pc.Add(ControlTypeEnum.ksControlCheckBox);
            cPar.Id = ID_PAR; cPar.Name = "переменный шаг (параболическая)";
            cPar.Hint = "r = r0 + b*phi^2: шаг растёт от центра к краю, " +
                        "общий радиальный рост тот же";
            cPar.Value = false;

            cW = pc.Add(ControlTypeEnum.ksControlEditReal);
            cW.Id = ID_W; cW.Name = "Ширина канала, мм"; cW.Value = 0.0;
            cW.Hint = "0 = одна линия. >0: две граничные спирали r±w/2 с торцами " +
                      "(змеевик, спиральный аппарат)";
            SetRange(cW, 0, 100000);

            cTin = pc.Add(ControlTypeEnum.ksControlEditReal);
            cTin.Id = ID_TIN; cTin.Name = "Хвост вход, мм"; cTin.Value = 0.0;
            cTin.Hint = "Прямой участок перед началом спирали (вывод кантки)";
            SetRange(cTin, 0, 100000);

            cTout = pc.Add(ControlTypeEnum.ksControlEditReal);
            cTout.Id = ID_TOUT; cTout.Name = "Хвост выход, мм"; cTout.Value = 0.0;
            cTout.Hint = "Прямой участок после конца спирали";
            SetRange(cTout, 0, 100000);

            cDir = pc.Add(ControlTypeEnum.ksControlListStr);
            cDir.Id = ID_DIR; cDir.Name = "Направление";
            cDir.Hint = "Намотка спирали относительно центра";
            IPropertyList ld = cDir as IPropertyList;
            ld.ClearList();
            ld.Add("против часовой");
            ld.Add("по часовой");
            ld.SetCurrentByIndex(0);

            pc.Add(ControlTypeEnum.ksControlGroupEnd);

            IPropertyControl g2 = pc.Add(ControlTypeEnum.ksControlGroupBegin);
            g2.Name = "Центр спирали";

            cX = pc.Add(ControlTypeEnum.ksControlEditReal);
            cX.Id = ID_X; cX.Name = "X, мм"; cX.Value = 0.0;
            SetRange(cX, -100000, 100000);

            cY = pc.Add(ControlTypeEnum.ksControlEditReal);
            cY.Id = ID_Y; cY.Name = "Y, мм"; cY.Value = 0.0;
            SetRange(cY, -100000, 100000);

            cCur = pc.Add(ControlTypeEnum.ksControlCheckBox);
            cCur.Id = ID_CUR; cCur.Name = "центр по курсору"; cCur.Value = true;
            cCur.Hint = "Взять центр в точке, где сейчас курсор чертежа (при построении)";

            cEnd = pc.Add(ControlTypeEnum.ksControlTextButton);
            cEnd.Id = ID_END; cEnd.Name = "Конец спирали";
            try { cEnd.Value = "указать по курсору"; } catch (Exception) { }
            cEnd.Hint = "Кнопка: взять R внешн. по позиции курсора и пересчитать " +
                        "шаг/длину под текущие витки";

            pc.Add(ControlTypeEnum.ksControlGroupEnd);

            IPropertyControl g3 = pc.Add(ControlTypeEnum.ksControlGroupBegin);
            g3.Name = "Служебное";

            cThin = pc.Add(ControlTypeEnum.ksControlCheckBox);
            cThin.Id = ID_THIN; cThin.Name = "построить тонкой линией";
            cThin.Hint = "Вспомогательная геометрия (стиль «тонкая линия»)";
            cThin.Value = false;

            cPrev = pc.Add(ControlTypeEnum.ksControlCheckBox);
            cPrev.Id = ID_PREV; cPrev.Name = "эскиз в чертеже";
            cPrev.Hint = "Показывать тонкую пробную спираль прямо на чертеже; " +
                         "обновляется при смене параметров, удаляется при «Ввод»/снятии";
            cPrev.Value = false;

            pc.Add(ControlTypeEnum.ksControlGroupEnd);

            cInfo = pc.Add(ControlTypeEnum.ksControlEditStr);
            cInfo.Id = ID_INFO; cInfo.Name = "Предпросмотр";
            cInfo.Hint = "Число узлов и приблизительная длина спирали";
            try { cInfo.Enable = false; } catch (Exception) { }
            cInfo.Value = "—";

            RestoreParams();
            UpdateVisibility();
            UpdateInfo();

            // подписка на события панели
            IConnectionPointContainer cpc = pm as IConnectionPointContainer;
            if (cpc != null)
            {
                Guid gi = typeof(ksPropertyManagerNotify).GUID;
                IConnectionPoint cp;
                cpc.FindConnectionPoint(ref gi, out cp);
                if (cp != null) cp.Advise(this, out cookie);
            }

            pm.ShowTabs();
            pm.Visible = true;
            Library.Log("panel created, cookie=" + cookie);
        }

        // ---------- сохранение/восстановление параметров сеанса (HKCU) ----------
        const string SETTINGS_KEY = @"Software\KompasSpiral";

        void RestoreParams()
        {
            try
            {
                using (var k = Microsoft.Win32.Registry.CurrentUser
                        .OpenSubKey(SETTINGS_KEY))
                {
                    if (k == null) return;
                    SetIf(cScheme, k.GetValue("scheme"));
                    SetIf(cTurns, k.GetValue("turns"));
                    SetIf(cStep, k.GetValue("step"));
                    SetIf(cLen, k.GetValue("len"));
                    SetIf(cRin, k.GetValue("rin"));
                    SetIf(cRout, k.GetValue("rout"));
                    SetIf(cTurns2, k.GetValue("turns2"));
                    SetIf(cStarts, k.GetValue("starts"));
                    SetIfBool(cPar, k.GetValue("par"));
                    SetIf(cW, k.GetValue("w"));
                    SetIf(cTin, k.GetValue("tin"));
                    SetIf(cTout, k.GetValue("tout"));
                    SetIf(cDir, k.GetValue("dir"));
                    SetIf(cX, k.GetValue("x"));
                    SetIf(cY, k.GetValue("y"));
                    SetIfBool(cCur, k.GetValue("cur"));
                    SetIfBool(cThin, k.GetValue("thin"));
                    Library.Log("params restored");
                }
            }
            catch (Exception ex) { Library.Log("params restore failed: " + ex.Message); }
        }

        static void SetIf(IPropertyControl c, object v)
        {
            if (c == null || v == null) return;
            try { c.Value = v; } catch (Exception) { }
        }
        static void SetIfBool(IPropertyControl c, object v)
        {
            if (c == null || v == null) return;
            try { c.Value = Convert.ToString(v) == "1"; } catch (Exception) { }
        }

        void SaveParams()
        {
            try
            {
                using (var k = Microsoft.Win32.Registry.CurrentUser
                        .CreateSubKey(SETTINGS_KEY))
                {
                    k.SetValue("scheme", (int)Val(cScheme, 0));
                    k.SetValue("turns", (int)Val(cTurns, 3));
                    k.SetValue("step", Val(cStep, 5.0));
                    k.SetValue("len", Val(cLen, 50.0));
                    k.SetValue("rin", Val(cRin, 5.0));
                    k.SetValue("rout", Val(cRout, 40.0));
                    k.SetValue("turns2", (int)Val(cTurns2, 4));
                    k.SetValue("starts", (int)Val(cStarts, 1));
                    k.SetValue("par", Bool(cPar) ? "1" : "0");
                    k.SetValue("w", Val(cW, 0));
                    k.SetValue("tin", Val(cTin, 0));
                    k.SetValue("tout", Val(cTout, 0));
                    k.SetValue("dir", (int)Val(cDir, 0));
                    k.SetValue("x", Val(cX, 0));
                    k.SetValue("y", Val(cY, 0));
                    k.SetValue("cur", Bool(cCur) ? "1" : "0");
                    k.SetValue("thin", Bool(cThin) ? "1" : "0");
                }
            }
            catch (Exception ex) { Library.Log("params save failed: " + ex.Message); }
        }

        // ---------- видимость полей по варианту ----------
        int SchemeIndex()
        {
            try { return (int)Val(cScheme, 0); } catch (Exception) { return 0; }
        }

        void UpdateVisibility()
        {
            if (pm == null) return;
            int sc = SchemeIndex();
            cTurns.Visible = sc == 0 || sc == 2;
            cStep.Visible = sc == 0;
            cLen.Visible = sc == 2;
            bool radii = sc == 1 || sc == 3;   // радиусы нужны и в лог-схеме
            cRin.Visible = radii;
            cRout.Visible = radii;
            cTurns2.Visible = radii;
            cPar.Visible = sc != 3;            // парабола — не для логарифмической
        }

        // ---------- поле информации: узлы и приблизительная длина ----------
        void UpdateInfo()
        {
            if (cInfo == null) return;
            try
            {
                int scheme; double step = 0, rin = 0, rout = 0, len = 0, turns;
                ReadGeometry(out scheme, out turns, out step, out rin, out rout, out len);
                int nodes; double L;
                SpiralEngine.Preview(scheme, turns, step, rin, rout, len,
                    Bool(cPar), (int)Val(cStarts, 1), Val(cW, 0), Val(cTin, 0),
                    Val(cTout, 0), out nodes, out L);
                if (nodes == 0) { cInfo.Value = "проверьте параметры"; return; }
                cInfo.Value = "≈ " + nodes + " узлов, длина ≈ " +
                              L.ToString("0.#") + " мм";
            }
            catch (Exception) { }
        }

        public void SetScheme(int idx)
        {
            cScheme.Value = idx;
            UpdateVisibility();
            UpdateInfo();
        }

        public string State()
        {
            if (pm == null) return "no panel";
            try
            {
                int l = 0, t = 0, r = 0, b = 0;
                pm.GetGabaritRect(out l, out t, out r, out b);
                return "visible=" + pm.Visible + " caption=" + pm.Caption +
                       " rect=" + l + "," + t + "," + r + "," + b;
            }
            catch (Exception ex) { return "state failed: " + ex.Message; }
        }

        static double Val(IPropertyControl c, double def)
        {
            try { return Convert.ToDouble(c.Value); } catch (Exception) { return def; }
        }

        static bool Bool(IPropertyControl c)
        {
            try
            {
                object v = c.Value;
                if (v is bool) return (bool)v;
                return Convert.ToInt32(v) != 0;
            }
            catch (Exception) { return false; }
        }

        // задать допустимый диапазон числового поля (если поле это поддерживает)
        static void SetRange(IPropertyControl c, double min, double max)
        {
            try
            {
                IPropertyEdit e = c as IPropertyEdit;
                if (e != null) e.SetValueRange(min, max);
            }
            catch (Exception) { }
        }

        // разбор геометрии из панели в параметры движка
        void ReadGeometry(out int scheme, out double turns, out double step,
            out double rin, out double rout, out double len)
        {
            int sc = SchemeIndex();
            if (sc == 3)
            {
                scheme = SpiralEngine.SCHEME_LOG;
                turns = Val(cTurns2, 4);
                rin = Val(cRin, 5); rout = Val(cRout, 40);
                step = len = 0;
            }
            else if (sc == 1)
            {
                scheme = SpiralEngine.SCHEME_RADII;
                turns = Val(cTurns2, 4);
                rin = Val(cRin, 5); rout = Val(cRout, 40);
                step = len = 0;
            }
            else if (sc == 2)
            {
                scheme = SpiralEngine.SCHEME_TURNS_LEN;
                turns = Val(cTurns, 3);
                len = Val(cLen, 50);
                step = rin = rout = 0;
            }
            else
            {
                scheme = SpiralEngine.SCHEME_TURNS_STEP;
                turns = Val(cTurns, 3);
                step = Val(cStep, 5.0);
                rin = rout = len = 0;
            }
        }

        // собрать полный набор параметров построения (кроме центра)
        void ReadOpts(out double width, out double tin, out double tout, out bool thin)
        {
            width = Val(cW, 0); tin = Val(cTin, 0); tout = Val(cTout, 0);
            thin = Bool(cThin);
        }

        // ---------- эскиз (предпросмотр) прямо в чертеже ----------
        void ClearSketch()
        {
            if (previewRefs.Count == 0) return;
            try
            {
                object k5 = Marshal.GetActiveObject("KOMPAS.Application.5");
                object d2 = SpiralEngine.Doc2D(k5);
                SpiralEngine.DeleteObjs(d2, previewRefs);
                Disp.LCall(k5, "Redraw");
            }
            catch (Exception ex) { Library.Log("sketch clear failed: " + ex.Message); }
        }

        void DrawSketch()
        {
            ClearSketch();
            if (!Bool(cPrev)) return;
            try
            {
                object k5 = Marshal.GetActiveObject("KOMPAS.Application.5");
                object d2 = SpiralEngine.Doc2D(k5);
                if (d2 == null) return;
                int scheme; double turns, step, rin, rout, len;
                ReadGeometry(out scheme, out turns, out step, out rin, out rout, out len);
                double width, tin, tout; bool thin;
                ReadOpts(out width, out tin, out tout, out thin);
                bool ccw = true;
                try { ccw = Convert.ToInt32(cDir.Value) == 0; } catch (Exception) { }
                SpiralEngine.Build(k5, Val(cX, 0), Val(cY, 0), scheme, turns, step,
                    rin, rout, len, (int)Val(cStarts, 1), Bool(cPar), !ccw,
                    width, tin, tout, true, previewRefs);
            }
            catch (Exception ex) { Library.Log("sketch failed: " + ex.Message); }
        }

        // кнопка «конец по курсору»: внешний радиус = расстояние от центра до
        // курсора; шаг/длину пересчитываем под текущие витки
        void EndByCursor()
        {
            try
            {
                object k5 = Marshal.GetActiveObject("KOMPAS.Application.5");
                object d2 = SpiralEngine.Doc2D(k5);
                if (d2 == null) return;
                double px, py;
                if (!SpiralEngine.CursorPos(d2, out px, out py)) return;
                double cx = Val(cX, 0), cy = Val(cY, 0);
                double R = Math.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
                if (R <= 0.001) return;
                int sc = SchemeIndex();
                if (sc == 0)
                {
                    double turns = Val(cTurns, 3);
                    cStep.Value = R * 2.0 * Math.PI / turns;
                }
                else if (sc == 1 || sc == 3)
                {
                    if (R > Val(cRin, 5)) cRout.Value = R;
                    else cRout.Value = Val(cRin, 5) + 1;
                }
                else
                {
                    cLen.Value = R;
                }
                UpdateInfo();
                DrawSketch();
                Library.Log("end by cursor R=" + R);
            }
            catch (Exception ex) { Library.Log("end cursor failed: " + ex.Message); }
        }

        // Построение по значениям панели
        void Build()
        {
            try
            {
                object k5 = Marshal.GetActiveObject("KOMPAS.Application.5");
                KompasObject kompas = (KompasObject)k5;
                ksDocument2D d2 = (ksDocument2D)kompas.ActiveDocument2D();
                if (d2 == null) { kompas.ksMessage("Открыт не 2D-чертёж"); return; }

                double cx, cy;
                bool byCursor = Bool(cCur);
                if (byCursor)
                {
                    double px, py;
                    if (d2.ksGetCursorPosition(out px, out py, 1) == 1)
                    { cx = px; cy = py; }
                    else { cx = Val(cX, 0); cy = Val(cY, 0); }
                }
                else { cx = Val(cX, 0); cy = Val(cY, 0); }

                bool ccw = true;
                try { ccw = Convert.ToInt32(cDir.Value) == 0; } catch (Exception) { }

                int scheme; double turns, step, rin, rout, len;
                ReadGeometry(out scheme, out turns, out step, out rin, out rout, out len);
                double width, tin, tout; bool thin;
                ReadOpts(out width, out tin, out tout, out thin);
                if ((scheme == SpiralEngine.SCHEME_RADII ||
                     scheme == SpiralEngine.SCHEME_LOG) && rout <= rin)
                {
                    kompas.ksMessage("Внешний радиус должен быть больше внутреннего");
                    return;
                }
                int starts = (int)Val(cStarts, 1);

                ClearSketch();   // эскиз не должен остаться под итоговой геометрией

                // единая геометрия и построение — в SpiralEngine (NURBS + откат)
                int cnt = SpiralEngine.Build(kompas, cx, cy, scheme, turns, step,
                    rin, rout, len, starts, Bool(cPar), !ccw,
                    width, tin, tout, thin, null);
                kompas.ksMessage("Спираль построена: " + cnt + " узлов/отрезков");
                Library.Log("panel build ok count=" + cnt);
                SaveParams();
            }
            catch (Exception ex)
            {
                Library.Log("panel build failed: " + ex.Message);
                try
                {
                    object kk = Marshal.GetActiveObject("KOMPAS.Application.5");
                    ((KompasObject)kk).ksMessage("Спираль не построена: " + ex.Message);
                }
                catch (Exception) { }
            }
        }

        // ---------- события панели свойств (ksPropertyManagerNotify) ----------
        public bool ButtonClick(int ButtonID)
        {
            Library.Log("panel ButtonClick " + ButtonID);
            if (ButtonID == (int)SpecPropertyButtonEnum.pbEnter)
                Build();
            else if (ButtonID == (int)SpecPropertyButtonEnum.pbEsc)
                ClearSketch();
            return true;
        }

        public bool ChangeControlValue(IPropertyControl Control)
        {
            if (Control != null && Control.Id == ID_SCHEME) UpdateVisibility();
            UpdateInfo();
            if (Control != null)
            {
                if (Control.Id == ID_PREV) DrawSketch();
                else if (Bool(cPrev)) DrawSketch();
            }
            return true;
        }

        public bool ControlCommand(IPropertyControl Control, int ButtonID)
        {
            if (Control != null && Control.Id == ID_END) EndByCursor();
            return true;
        }
        public bool ButtonUpdate(int ButtonID, ref int Check, ref bool Enable) { return true; }
        public bool ProcessActivate() { return true; }
        public bool ProcessDeactivate() { ClearSketch(); return true; }
        public bool CommandHelp(int Id) { return true; }
        public bool SelectItem(IPropertyControl Control, int Index, bool Select) { return true; }
        public bool CheckItem(IPropertyControl Control, int Index, bool Check) { return true; }
        public bool ChangeActiveTab(int TabIndex) { return true; }
        public bool EditFocus(IPropertyControl Control, bool Set) { return true; }
        public bool UserMenuCommand(IPropertyControl Control, int MenuID) { return true; }
        public bool LayoutChanged() { return true; }
        public bool GetContextMenuType(int LX, int LY, ref int ContextMenuType) { return true; }
        public bool FillContextPanel(IProcessContextPanel ContextPanel) { return false; }
        public bool FillContextIconMenu(IProcessContextIconMenu ContextMenu) { return false; }
        public bool EndEditItem(IPropertyControl Control, int Index) { return true; }
        public bool ChangeTabExpanded(int TabIndex) { return true; }
        public bool DoubleClickItem(IPropertyControl Control, int Index) { return true; }
    }
}
