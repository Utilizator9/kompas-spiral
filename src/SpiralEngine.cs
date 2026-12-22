// Движок: спираль на активном 2D чертеже. Единый объект — NURBS-сплайн
// (ksNurbs -> ksNurbsPoint -> ksEndObj, порядок по SDK); если сплайн не
// выходит, откат на отрезки ksLineSeg. Центр — позиция курсора
// (ksGetCursorPosition, memid 30 из Ks_TLB, с привязками type=1) или X/Y.
// Работает с КОМПАС-3D v22 и новее (API5 через KompasObject).
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Kompas6API5;
using Kompas6Constants;

namespace KompasSpiral
{
    public static class SpiralEngine
    {
        public const int SCHEME_TURNS_STEP = 1;   // витки + шаг
        public const int SCHEME_RADII      = 2;   // внутр. радиус + внешн. радиус + витки
        public const int SCHEME_TURNS_LEN  = 3;   // витки + длина (радиальный рост), шаг сам

        public static object Doc2D(object kompas5)
        {
            return Disp.LCall(kompas5, "ActiveDocument2D");
        }

        // Текущая позиция курсора на чертеже (type=1 — с привязками).
        // Возвращает false, если курсор не на поле чертежа.
        public static bool CursorPos(object d2, out double x, out double y)
        {
            x = y = 0;
            if (d2 == null) return false;
            int id = Disp.NameId(d2, "ksGetCursorPosition");
            if (id == int.MinValue) id = 30;   // DISPID из Ks_TLB (GetIDsOfNames у этого объекта не работает)
            // порядок объявления: F(double* x, double* y, long type) — out-параметры первые
            return Disp.OutLead(d2, id, (int)1, out x, out y);
        }

        static double ClampTurns(double turns)
        {
            if (turns < 1) turns = 1;
            if (turns > 1000) turns = 1000;
            return turns;
        }

        // r(a) — радиус как функция неотрицательного угла a (0..totalAngle).
        // parabolic=true — переменный шаг (параболическая Архимеда r=r0+b*a^2),
        // общий радиальный рост за витки остаётся тем же, что у линейной.
        static Func<double, double> RadiusFn(int scheme, double turns,
            double step, double rin, double rout, double len, bool parabolic)
        {
            double TA = 2.0 * Math.PI * turns;
            if (scheme == SCHEME_RADII)
            {
                if (rout <= 0 || rout <= rin)
                    throw new Exception("внешний радиус должен быть больше внутреннего и > 0");
                if (parabolic)
                {
                    double b = (rout - rin) / (TA * TA);
                    return a => rin + b * a * a;
                }
                double dr = (rout - rin) / TA;
                return a => rin + dr * a;
            }
            if (scheme == SCHEME_TURNS_LEN)
            {
                if (len <= 0) throw new Exception("длина (радиальный рост) должна быть > 0");
                if (parabolic)
                {
                    double b = len / (TA * TA);
                    return a => b * a * a;
                }
                double dr = len / TA;
                return a => dr * a;
            }
            // SCHEME_TURNS_STEP
            if (step <= 0) throw new Exception("шаг должен быть > 0");
            if (parabolic)
            {
                // рост за витки = step*turns  =>  b*TA^2 = step*turns
                double b = step / (4.0 * Math.PI * Math.PI * turns);
                return a => b * a * a;
            }
            double dr2 = step / (2.0 * Math.PI);
            return a => dr2 * a;
        }

        // Число узлов при данном разрешении (те же границы, что в Build)
        static int NodeCount(double turns, int nodesPerTurn)
        {
            if (nodesPerTurn < 8 || nodesPerTurn > 720) nodesPerTurn = 48;
            int nodes = (int)Math.Ceiling(turns * nodesPerTurn);
            if (nodes < 24) nodes = 24;
            if (nodes > 2000) nodes = 2000;
            return nodes;
        }

        // Предпросмотр для поля информации панели: узлы и приблизительная
        // длина дуги (поpolyline с тем же шагом), мм. Ошибки параметров гасит.
        public static void Preview(int scheme, double turns, double step,
            double rin, double rout, double len, bool parabolic, int starts,
            out int nodes, out double length)
        {
            nodes = 0; length = 0;
            try
            {
                turns = ClampTurns(turns);
                Func<double, double> r = RadiusFn(scheme, turns, step, rin, rout, len, parabolic);
                nodes = NodeCount(turns, 48);
                double TA = 2.0 * Math.PI * turns, dphi = TA / nodes;
                double px = 0, py = 0, L = 0;
                for (int i = 0; i <= nodes; i++)
                {
                    double a = dphi * i, rr = r(a);
                    double x = rr * Math.Cos(a), y = rr * Math.Sin(a);
                    if (i > 0) L += Math.Sqrt((x - px) * (x - px) + (y - py) * (y - py));
                    px = x; py = y;
                }
                length = L * Math.Max(1, starts);
            }
            catch (Exception) { }
        }

        // Строит спираль (starts заходов, повёрнутых на 360/start); возвращает
        // суммарное число узлов (при откате на отрезки — их количество).
        public static int Build(object kompas5, double cx, double cy, int scheme,
            double turns, double step, double rin, double rout, double len,
            int starts, bool parabolic, bool clockwise)
        {
            object d2 = Doc2D(kompas5);
            if (d2 == null) throw new Exception("нет активного 2D документа");
            turns = ClampTurns(turns);
            if (starts < 1) starts = 1;
            if (starts > 12) starts = 12;
            Func<double, double> r = RadiusFn(scheme, turns, step, rin, rout, len, parabolic);
            int nodes = NodeCount(turns, 48);
            double TA = 2.0 * Math.PI * turns, dphi = TA / nodes;
            // математический положительный угол = против часовой, поэтому
            // по часовой — знак минус
            double sign = clockwise ? -1.0 : 1.0;

            int total = 0;
            for (int s = 0; s < starts; s++)
            {
                double phi0 = 2.0 * Math.PI * s / starts;
                List<double> xs = new List<double>(nodes + 1);
                List<double> ys = new List<double>(nodes + 1);
                for (int i = 0; i <= nodes; i++)
                {
                    double a = dphi * i;
                    double rr = r(a);
                    double ang = sign * (a + phi0);
                    xs.Add(cx + rr * Math.Cos(ang));
                    ys.Add(cy + rr * Math.Sin(ang));
                }
                total += DrawBranch(d2, xs, ys);
            }
            if (total == 0) throw new Exception("ничего не построено");
            Disp.LCall(kompas5, "Redraw");
            return total;
        }

        // Одна ветвь: NURBS, при неудаче — отрезки
        static int DrawBranch(object d2, List<double> xs, List<double> ys)
        {
            int n = xs.Count - 1;
            try
            {
                ksDocument2D dd = d2 as ksDocument2D;
                if (dd != null && dd.ksNurbs((short)3, false, 1) != 0)
                {
                    KompasObject k5 = null;
                    try { k5 = (KompasObject)Marshal.GetActiveObject("KOMPAS.Application.5"); }
                    catch (Exception) { }
                    ksNurbsPointParam par = k5 != null
                        ? (ksNurbsPointParam)k5.GetParamStruct(
                            (short)StructType2DEnum.ko_NurbsPointParam)
                        : null;
                    if (par != null)
                    {
                        par.Init();
                        bool nok = true;
                        for (int i = 0; i <= n; i++)
                        {
                            par.x = xs[i]; par.y = ys[i]; par.weight = 1;
                            if (dd.ksNurbsPoint(par) == 0) { nok = false; break; }
                        }
                        int spRef = nok ? dd.ksEndObj() : 0;
                        if (spRef != 0)
                        {
                            Library.Log("nurbs ok ref=" + spRef + " nodes=" + (n + 1));
                            return n + 1;
                        }
                        Library.Log("nurbs failed: ksEndObj=0");
                    }
                }
            }
            catch (Exception) { /* откат на отрезки ниже */ }

            int drawn = 0;
            for (int i = 0; i < n; i++)
            {
                object rr = Disp.LCall(d2, "ksLineSeg",
                    xs[i], ys[i], xs[i + 1], ys[i + 1], (int)1);
                if (rr != null) drawn++;
            }
            return drawn;
        }
    }
}
