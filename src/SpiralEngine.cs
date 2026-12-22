// Движок: спираль на активном 2D чертеже. Единый объект — NURBS-сплайн
// (ksNurbs -> ksNurbsPoint -> ksEndObj, порядок по SDK); если сплайн не
// выходит, откат на отрезки ksLineSeg. Центр — позиция курсора
// (ksGetCursorPosition, memid 30 из Ks_TLB, с привязками type=1) или X/Y.
using System;
using System.Collections.Generic;
using Kompas6API5;
using Kompas6Constants;

namespace KompasSpiral
{
    public static class SpiralEngine
    {
        public const int SCHEME_TURNS_STEP = 1;   // витки + шаг
        public const int SCHEME_RADII      = 2;   // внутр. радиус + внешн. радиус + витки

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

        // Строит спираль единым NURBS-сплайном; возвращает число узлов
        // (при откате на отрезки — их количество).
        public static int Build(object kompas5, double cx, double cy, int scheme,
            double turns, double step, double rin, double rout,
            bool clockwise, int nodesPerTurn)
        {
            object d2 = Doc2D(kompas5);
            if (d2 == null) throw new Exception("нет активного 2D документа");
            if (turns <= 0) turns = 1;
            if (nodesPerTurn < 8 || nodesPerTurn > 720) nodesPerTurn = 48;

            double totalAngle = 2.0 * Math.PI * turns;
            double r0 = 0, dr = 0;
            if (scheme == SCHEME_RADII)
            {
                if (rout <= 0 || rout <= rin)
                    throw new Exception("внешний радиус должен быть больше внутреннего и > 0");
                r0 = rin;
                dr = (rout - rin) / totalAngle;
            }
            else
            {
                if (step <= 0) throw new Exception("шаг должен быть > 0");
                r0 = 0;
                dr = step / (2.0 * Math.PI);
            }

            int nodes = (int)Math.Ceiling(turns * nodesPerTurn);
            if (nodes < 24) nodes = 24;
            if (nodes > 2000) nodes = 2000;
            // математический положительный угол = против часовой, поэтому
            // по часовой — знак минус
            double sign = clockwise ? -1.0 : 1.0;
            double dphi = sign * totalAngle / nodes;

            List<double> xs = new List<double>(nodes + 1);
            List<double> ys = new List<double>(nodes + 1);
            for (int i = 0; i <= nodes; i++)
            {
                double phi = dphi * i;                 // знак уже в dphi
                double r = r0 + dr * Math.Abs(phi);
                xs.Add(cx + r * Math.Cos(phi));
                ys.Add(cy + r * Math.Sin(phi));
            }

            // --- основной путь: единый NURBS-сплайн (interop, как в панели) ---
            try
            {
                KompasObject k5 = kompas5 as KompasObject;
                ksDocument2D dd = d2 as ksDocument2D;
                if (k5 != null && dd != null)
                {
                    if (dd.ksNurbs((short)3, false, 1) != 0)
                    {
                        ksNurbsPointParam par = (ksNurbsPointParam)k5.GetParamStruct(
                            (short)StructType2DEnum.ko_NurbsPointParam);
                        if (par != null)
                        {
                            par.Init();
                            bool nok = true;
                            for (int i = 0; i <= nodes; i++)
                            {
                                par.x = xs[i]; par.y = ys[i]; par.weight = 1;
                                if (dd.ksNurbsPoint(par) == 0) { nok = false; break; }
                            }
                            int spRef = nok ? dd.ksEndObj() : 0;
                            if (spRef != 0)
                            {
                                Library.Log("nurbs ok ref=" + spRef + " nodes=" + (nodes + 1));
                                return nodes + 1;
                            }
                            Library.Log("nurbs failed: ksEndObj=0");
                        }
                    }
                }
            }
            catch (Exception) { /* откат на отрезки ниже */ }

            // --- откат: набор отрезков ---
            int drawn = 0;
            for (int i = 0; i < nodes; i++)
            {
                object r = Disp.LCall(d2, "ksLineSeg",
                    xs[i], ys[i], xs[i + 1], ys[i + 1], (int)1);
                if (r != null) drawn++;
            }
            if (drawn == 0) throw new Exception("ни сплайн, ни ksLineSeg не построили ничего");
            Disp.LCall(kompas5, "Redraw");
            return drawn;
        }
    }
}
