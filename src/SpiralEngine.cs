// Движок: спираль на активном 2D чертеже через API5 (как в записанных макросах).
// ksDocument2D.ksLineSeg(x1,y1,x2,y2,style) — отрезки; центр — позиция курсора
// (ksGetCursorPosition, memid 30 из Ks_TLB, с привязками type=1) или X/Y вручную.
using System;
using System.Collections.Generic;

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

        // Строит спираль; возвращает число построенных отрезков.
        public static int Build(object kompas5, double cx, double cy, int scheme,
            double turns, double step, double rin, double rout,
            bool clockwise, int segPerTurn)
        {
            object d2 = Doc2D(kompas5);
            if (d2 == null) throw new Exception("нет активного 2D документа");
            if (turns <= 0) turns = 1;
            if (segPerTurn < 8 || segPerTurn > 720) segPerTurn = 72;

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

            int segs = (int)Math.Ceiling(turns * segPerTurn);
            if (segs > 4000) segs = 4000;
            double sign = clockwise ? 1.0 : -1.0;
            double dphi = sign * totalAngle / segs;

            List<double> xs = new List<double>(segs + 1);
            List<double> ys = new List<double>(segs + 1);
            for (int i = 0; i <= segs; i++)
            {
                double phi = dphi * i;                 // знак уже в dphi
                double r = r0 + dr * Math.Abs(phi);
                xs.Add(cx + r * Math.Cos(phi));
                ys.Add(cy + r * Math.Sin(phi));
            }

            int drawn = 0;
            for (int i = 0; i < segs; i++)
            {
                object r = Disp.LCall(d2, "ksLineSeg",
                    xs[i], ys[i], xs[i + 1], ys[i + 1], (int)1);
                if (r != null) drawn++;
            }
            if (drawn == 0) throw new Exception("ksLineSeg не построил ни одного отрезка");
            Disp.LCall(kompas5, "Redraw");
            return drawn;
        }
    }
}
