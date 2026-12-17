// Стандартная панель свойств КОМПАСа (библиотечная) для «Спирали».
// Официальный путь: IApplication.CreatePropertyManager(true) — см. пример
// АСКОН SDK\Samples\CSharp\Automation\Step12.
using System;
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
                  ID_Y = 1009, ID_CUR = 1010;

        static PropPanel inst;

        public static PropPanel Inst { get { return inst; } }

        IPropertyManager pm;
        IPropertyControl cScheme, cTurns, cStep, cRin, cRout, cTurns2, cDir, cX, cY, cCur;
        int cookie;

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
            pm.Caption = "Спираль";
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
            ls.SetCurrentByIndex(0);

            cTurns = pc.Add(ControlTypeEnum.ksControlEditInt);
            cTurns.Id = ID_TURNS; cTurns.Name = "Витки"; cTurns.Value = 3;
            SetRange(cTurns, 1, 1000);

            cStep = pc.Add(ControlTypeEnum.ksControlEditReal);
            cStep.Id = ID_STEP; cStep.Name = "Шаг, мм"; cStep.Value = 5.0;
            SetRange(cStep, 0.01, 10000);

            cRin = pc.Add(ControlTypeEnum.ksControlEditReal);
            cRin.Id = ID_RIN; cRin.Name = "R внутр., мм"; cRin.Value = 5.0;
            SetRange(cRin, 0, 100000);

            cRout = pc.Add(ControlTypeEnum.ksControlEditReal);
            cRout.Id = ID_ROUT; cRout.Name = "R внешн., мм"; cRout.Value = 40.0;
            SetRange(cRout, 0.01, 100000);

            cTurns2 = pc.Add(ControlTypeEnum.ksControlEditInt);
            cTurns2.Id = ID_TURNS2; cTurns2.Name = "Витки"; cTurns2.Value = 4;
            SetRange(cTurns2, 1, 1000);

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

            pc.Add(ControlTypeEnum.ksControlGroupEnd);

            UpdateVisibility();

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

        void UpdateVisibility()
        {
            if (pm == null) return;
            bool scheme0 = true;
            try { scheme0 = Convert.ToInt32(cScheme.Value) == 0; } catch (Exception) { }
            cTurns.Visible = scheme0;
            cStep.Visible = scheme0;
            cRin.Visible = !scheme0;
            cRout.Visible = !scheme0;
            cTurns2.Visible = !scheme0;
            Library.Log("visibility: scheme0=" + scheme0 +
                        " turns=" + cTurns.Visible + " rin=" + cRin.Visible);
        }

        public void SetScheme(int idx)
        {
            cScheme.Value = idx;
            UpdateVisibility();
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
                bool byCursor = false;
                try { byCursor = Convert.ToBoolean(cCur.Value); } catch (Exception) { }
                if (byCursor)
                {
                    double px, py;
                    if (d2.ksGetCursorPosition(out px, out py, 1) == 1)
                    { cx = px; cy = py; }
                    else { cx = Val(cX, 0); cy = Val(cY, 0); }
                }
                else { cx = Val(cX, 0); cy = Val(cY, 0); }

                bool scheme0 = true;
                try { scheme0 = Convert.ToInt32(cScheme.Value) == 0; } catch (Exception) { }
                bool ccw = true;
                try { ccw = Convert.ToInt32(cDir.Value) == 0; } catch (Exception) { }

                double r0, r1, b; int turns;
                if (scheme0)
                {
                    turns = (int)Val(cTurns, 3);
                    double step = Val(cStep, 5.0);
                    b = step / (2 * Math.PI);
                    r0 = 0; r1 = b * 2 * Math.PI * turns;
                }
                else
                {
                    turns = (int)Val(cTurns2, 4);
                    r0 = Val(cRin, 5); r1 = Val(cRout, 40);
                    if (r1 <= r0)
                    {
                        kompas.ksMessage("Внешний радиус должен быть больше внутреннего");
                        return;
                    }
                    b = (r1 - r0) / (2 * Math.PI * turns);
                }
                if (turns < 1) turns = 1;
                double phiMax = 2 * Math.PI * turns;
                int nodes = Math.Max(24, turns * 48);   // узлов на виток
                if (nodes > 2000) nodes = 2000;
                double sgn = ccw ? 1 : -1;

                double ph0 = scheme0 ? 0 : (r0 <= 1e-9 ? 0 : r0 / b);

                // Единый объект вместо набора отрезков: NURBS-сплайн.
                // Порядок построения по SDK: ksNurbs(порядок,замыкание,стиль),
                // затем узлы ksNurbsPoint(ksNurbsPointParam), завершение ksEndObj().
                if (d2.ksNurbs((short)3, false, 1) == 0)
                {
                    kompas.ksMessage("Не удалось начать построение сплайна");
                    return;
                }
                ksNurbsPointParam par = (ksNurbsPointParam)kompas.GetParamStruct(
                    (short)StructType2DEnum.ko_NurbsPointParam);
                if (par == null) { kompas.ksMessage("Нет структуры узла NURBS"); return; }
                par.Init();
                for (int i = 0; i <= nodes; i++)
                {
                    double ph = ph0 + phiMax * i / nodes;
                    double rr = b * ph;
                    par.x = cx + rr * Math.Cos(sgn * ph);
                    par.y = cy + rr * Math.Sin(sgn * ph);
                    par.weight = 1;
                    if (d2.ksNurbsPoint(par) == 0)
                    {
                        kompas.ksMessage("Ошибка узла сплайна (node " + i + ")");
                        return;
                    }
                }
                int spRef = d2.ksEndObj();
                if (spRef == 0)
                {
                    kompas.ksMessage("Сплайн не создан");
                    return;
                }
                kompas.ksMessage("Спираль построена: единый NURBS-сплайн, "
                                 + (nodes + 1) + " узлов");
                Library.Log("panel build ok nurbs ref=" + spRef + " nodes=" + (nodes + 1));
            }
            catch (Exception ex)
            {
                Library.Log("panel build failed: " + ex.Message);
            }
        }

        // ---------- события панели свойств (ksPropertyManagerNotify) ----------
        public bool ButtonClick(int ButtonID)
        {
            Library.Log("panel ButtonClick " + ButtonID);
            if (ButtonID == (int)SpecPropertyButtonEnum.pbEnter)
                Build();
            return true;
        }

        public bool ChangeControlValue(IPropertyControl Control)
        {
            if (Control != null && Control.Id == ID_SCHEME) UpdateVisibility();
            return true;
        }

        public bool ControlCommand(IPropertyControl Control, int ButtonID) { return true; }
        public bool ButtonUpdate(int ButtonID, ref int Check, ref bool Enable) { return true; }
        public bool ProcessActivate() { return true; }
        public bool ProcessDeactivate() { return true; }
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
