// Движок: спираль на активном 2D чертеже. Единый объект — NURBS-сплайн
// (ksNurbs -> ksNurbsPoint -> ksEndObj, порядок по SDK); если сплайн не
// выходит, откат на отрезки ksLineSeg. Центр — позиция курсора
// (ksGetCursorPosition, memid 30 из Ks_TLB, с привязками type=1) или X/Y.
// Схемы: витки+шаг / радиусы+витки / витки+длина / логарифмическая.
// Опции: ширина канала (две граничные спирали r±w/2 + торцы), прямые хвосты
// на входе/выходе, тонкая линия (ksSetObjectStyle, ksCSThin).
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
        public const int SCHEME_LOG        = 4;   // логарифмическая r = r1 * e^(k*phi)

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
            if (scheme == SCHEME_LOG)
            {
                if (rin <= 0) throw new Exception(
                    "для логарифмической спирали внутренний радиус должен быть > 0");
                if (rout <= rin) throw new Exception(
                    "внешний радиус должен быть больше внутреннего");
                double k = Math.Log(rout / rin) / TA;
                return a => rin * Math.Exp(k * a);
            }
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

        static double PolyLen(List<double> xs, List<double> ys)
        {
            double L = 0;
            for (int i = 1; i < xs.Count; i++)
            {
                double dx = xs[i] - xs[i - 1], dy = ys[i] - ys[i - 1];
                L += Math.Sqrt(dx * dx + dy * dy);
            }
            return L;
        }

        // Точки одной ветви (без хвостов): угол a, радиус rr(a), поворот phi0,
        // знак направления sign; смещение dr по радиусу (для границ канала).
        static void BranchPoints(double cx, double cy, Func<double, double> r,
            double TA, int nodes, double phi0, double sign, double dr,
            List<double> xs, List<double> ys)
        {
            double dphi = TA / nodes;
            for (int i = 0; i <= nodes; i++)
            {
                double a = dphi * i;
                double rr = Math.Max(0, r(a) + dr);
                double ang = sign * (a + phi0);
                xs.Add(cx + rr * Math.Cos(ang));
                ys.Add(cy + rr * Math.Sin(ang));
            }
        }

        // Продлить ломаную прямолинейными хвостами: tail_in — назад от первой
        // точки по касательной, tail_out — вперёд от последней.
        static void AddTails(List<double> xs, List<double> ys,
            double tail_in, double tail_out)
        {
            if (xs.Count < 2) return;
            if (tail_out > 0)
            {
                int n = xs.Count - 1;
                double dx = xs[n] - xs[n - 1], dy = ys[n] - ys[n - 1];
                double d = Math.Sqrt(dx * dx + dy * dy);
                if (d > 1e-12)
                {
                    xs.Add(xs[n] + dx / d * tail_out);
                    ys.Add(ys[n] + dy / d * tail_out);
                }
            }
            if (tail_in > 0)
            {
                double dx = xs[1] - xs[0], dy = ys[1] - ys[0];
                double d = Math.Sqrt(dx * dx + dy * dy);
                if (d > 1e-12)
                {
                    xs.Insert(0, xs[0] - dx / d * tail_in);
                    ys.Insert(0, ys[0] - dy / d * tail_in);
                }
            }
        }

        // Полная геометрия текущего задания: список ломаных (по одной на ветвь
        // и границу канала), уже с хвостами; плюс длина отсечки канала (для
        // оценки), либо 0. Единый источник для Preview и Build.
        static List<List<double>> Geometry(int scheme, double turns, double step,
            double rin, double rout, double len, int starts, bool parabolic,
            double width, double tail_in, double tail_out, double TA)
        {
            Func<double, double> r = RadiusFn(scheme, turns, step, rin, rout, len, parabolic);
            int nodes = NodeCount(turns, 48);
            if (starts < 1) starts = 1;
            if (starts > 12) starts = 12;
            double sign = 1.0; // ориентация задаётся вызывающим (cw -> -1)
            List<List<double>> parts = new List<List<double>>();
            for (int s = 0; s < starts; s++)
            {
                double phi0 = 2.0 * Math.PI * s / starts;
                if (width > 0)
                {
                    List<double> ax = new List<double>(nodes + 3), ay = new List<double>(nodes + 3);
                    List<double> bx = new List<double>(nodes + 3), by = new List<double>(nodes + 3);
                    BranchPoints(0, 0, r, TA, nodes, phi0, sign, width / 2, ax, ay);
                    BranchPoints(0, 0, r, TA, nodes, phi0, sign, -width / 2, bx, by);
                    AddTails(ax, ay, tail_in, tail_out);
                    AddTails(bx, by, tail_in, tail_out);
                    parts.Add(ax); parts.Add(ay);
                    parts.Add(bx); parts.Add(by);
                    // торцы канала: старт и финиш
                    parts.Add(new List<double> { ax[0], bx[0] });
                    parts.Add(new List<double> { ay[0], by[0] });
                    parts.Add(new List<double> { ax[ax.Count - 1], bx[bx.Count - 1] });
                    parts.Add(new List<double> { ay[ay.Count - 1], by[by.Count - 1] });
                }
                else
                {
                    List<double> x = new List<double>(nodes + 3), y = new List<double>(nodes + 3);
                    BranchPoints(0, 0, r, TA, nodes, phi0, sign, 0, x, y);
                    AddTails(x, y, tail_in, tail_out);
                    parts.Add(x); parts.Add(y);
                }
            }
            return parts;
        }

        // Предпросмотр для поля информации панели: узлы и приблизительная
        // длина (по всем ветвям/границам/хвостам), мм. Ошибки гасит.
        public static void Preview(int scheme, double turns, double step,
            double rin, double rout, double len, bool parabolic, int starts,
            double width, double tail_in, double tail_out,
            out int nodes, out double length)
        {
            nodes = 0; length = 0;
            try
            {
                turns = ClampTurns(turns);
                RadiusFn(scheme, turns, step, rin, rout, len, parabolic); // проверка
                double TA = 2.0 * Math.PI * turns;
                List<List<double>> g = Geometry(scheme, turns, step, rin, rout,
                    len, starts, parabolic, width, tail_in, tail_out, TA);
                double L = 0; int N = 0;
                for (int i = 0; i < g.Count; i += 2)
                {
                    L += PolyLen(g[i], g[i + 1]);
                    N += g[i].Count;
                }
                nodes = N; length = L;
            }
            catch (Exception) { }
        }

        // Строит геометрию в чертеже (центр cx,cy; cw — по часовой).
        // thin=true — тонкой линией (служебная). refs — собрать ссылки на
        // созданные объекты (для последующего удаления предпросмотра).
        // Возвращает суммарное число узлов/отрезков.
        public static int Build(object kompas5, double cx, double cy, int scheme,
            double turns, double step, double rin, double rout, double len,
            int starts, bool parabolic, bool clockwise,
            double width, double tail_in, double tail_out, bool thin,
            List<int> refs)
        {
            object d2 = Doc2D(kompas5);
            if (d2 == null) throw new Exception("нет активного 2D документа");
            turns = ClampTurns(turns);
            double TA = 2.0 * Math.PI * turns;
            List<List<double>> g = Geometry(scheme, turns, step, rin, rout,
                len, starts, parabolic, width, tail_in, tail_out, TA);
            double sign = clockwise ? -1.0 : 1.0;
            ksDocument2D dd = d2 as ksDocument2D;
            int total = 0;
            for (int i = 0; i < g.Count; i += 2)
            {
                List<double> xs = ShiftX(g[i], cx), ys = ShiftX(g[i + 1], cy);
                // зеркало по X для построения по часовой
                if (clockwise)
                    for (int j = 0; j < xs.Count; j++) ys[j] = -ys[j];
                if (xs.Count == 2)
                    total += DrawSegment(dd, d2, xs[0], ys[0], xs[1], ys[1], thin, refs);
                else
                    total += DrawBranch(dd, d2, xs, ys, thin, refs);
            }
            if (total == 0) throw new Exception("ничего не построено");
            Disp.LCall(kompas5, "Redraw");
            return total;
        }

        // Короткий путь для существующих вызовов (без новых опций)
        public static int Build(object kompas5, double cx, double cy, int scheme,
            double turns, double step, double rin, double rout, double len,
            int starts, bool parabolic, bool clockwise)
        {
            return Build(kompas5, cx, cy, scheme, turns, step, rin, rout, len,
                starts, parabolic, clockwise, 0, 0, 0, false, null);
        }

        static List<double> ShiftX(List<double> v, double c)
        {
            List<double> r = new List<double>(v.Count);
            for (int i = 0; i < v.Count; i++) r.Add(v[i] + c);
            return r;
        }

        static void SetThin(ksDocument2D dd, object d2, int objRef)
        {
            if (objRef == 0) return;
            try
            {
                if (dd != null) dd.ksSetObjectStyle(objRef, (int)ksCurveStyleEnum.ksCSThin);
            }
            catch (Exception) { }
        }

        static int DrawSegment(ksDocument2D dd, object d2,
            double x1, double y1, double x2, double y2, bool thin, List<int> refs)
        {
            object rr = Disp.LCall(d2, "ksLineSeg", x1, y1, x2, y2, (int)1);
            if (rr == null) return 0;
            int rf = ToRef(rr);
            if (thin) SetThin(dd, d2, rf);
            if (refs != null && rf != 0) refs.Add(rf);
            return 1;
        }

        static int ToRef(object rr)
        {
            try { return Convert.ToInt32(rr); } catch (Exception) { return 0; }
        }

        // Одна ветвь: NURBS, при неудаче — отрезки
        static int DrawBranch(ksDocument2D dd, object d2, List<double> xs,
            List<double> ys, bool thin, List<int> refs)
        {
            int n = xs.Count - 1;
            try
            {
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
                            if (thin) SetThin(dd, d2, spRef);
                            if (refs != null) refs.Add(spRef);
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
                drawn += DrawSegment(dd, d2, xs[i], ys[i], xs[i + 1], ys[i + 1], thin, refs);
            return drawn;
        }

        // Удалить объекты по собранным ссылкам (снятие предпросмотра).
        public static void DeleteObjs(object d2, List<int> refs)
        {
            if (d2 == null || refs == null) return;
            ksDocument2D dd = d2 as ksDocument2D;
            foreach (int rf in refs)
            {
                try
                {
                    if (dd != null) dd.ksDeleteObj(rf);
                    else Disp.LCall(d2, "ksDeleteObj", rf);
                }
                catch (Exception) { }
            }
            refs.Clear();
        }
    }
}
