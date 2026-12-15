// Окно параметров спирали. План-минимум: компактная панель, прижатая
// к правому краю окна КОМПАСа (TopMost), два режима параметров на выбор.
using System;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace KompasSpiral
{
    public class SpiralForm : Form
    {
        readonly object kompas5;

        ComboBox cbScheme, cbDir;
        TextBox tbTurns, tbStep, tbRin, tbRout, tbX, tbY;
        Label lblTurns, lblStep, lblRin, lblRout;
        Label lblCenter, lblStatus;
        CheckBox cbCursor;
        System.Windows.Forms.Timer dockTimer, pollTimer;
        double lastCx, lastCy; bool lastOk;

        [StructLayout(LayoutKind.Sequential)]
        struct RECT { public int left, top, right, bottom; }
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);

        public SpiralForm(object kompas)
        {
            kompas5 = kompas;
            BuildUi();
            StartPosition = FormStartPosition.Manual;
            DockRight();
            dockTimer = new System.Windows.Forms.Timer { Interval = 1500 };
            dockTimer.Tick += (s, e) => DockRight();
            dockTimer.Start();
        }

        void BuildUi()
        {
            Text = "Спираль";
            FormBorderStyle = FormBorderStyle.SizableToolWindow;
            ClientSize = new Size(300, 330);
            MinimumSize = new Size(280, 300);
            TopMost = true;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Font = new Font("Segoe UI", 9f);
            KeyPreview = true;

            // Опрос позиции курсора: пока мышь на чертеже — запоминаем центр.
            // Это даёт «выбор точки»: навёл курсор — нажал «Построить».
            pollTimer = new System.Windows.Forms.Timer { Interval = 300 };
            pollTimer.Tick += (s, e) =>
            {
                try
                {
                    object d2 = SpiralEngine.Doc2D(kompas5);
                    double px, py;
                    if (d2 != null && SpiralEngine.CursorPos(d2, out px, out py))
                    {
                        lastCx = px; lastCy = py; lastOk = true;
                        if (cbCursor.Checked)
                            lblCenter.Text = string.Format(
                                "Центр (курсор): X={0:F2}  Y={1:F2}", px, py);
                    }
                }
                catch (Exception) { }
            };
            pollTimer.Start();

            int y = 12, lx = 12, cx1 = 130, w = 150;

            Controls.Add(MakeLabel("Параметры:", lx, y, 120));
            cbScheme = new ComboBox { Left = cx1, Top = y - 3, Width = w,
                DropDownStyle = ComboBoxStyle.DropDownList };
            cbScheme.Items.AddRange(new object[] {
                "витки + шаг", "радиусы + витки" });
            cbScheme.SelectedIndex = 0;
            cbScheme.SelectedIndexChanged += (s, e) => UpdateScheme();
            Controls.Add(cbScheme);
            y += 30;

            // Три общие строки: y (1), y+28 (2), y+56 (3).
            lblTurns  = MakeLabel("Витки", lx, y, 110);
            tbTurns   = MakeBox(cx1, y, w, "3");
            lblStep   = MakeLabel("Шаг, мм", lx, y + 28, 110);
            tbStep    = MakeBox(cx1, y + 28, w, "5");
            lblRin    = MakeLabel("Внутр. радиус, мм", lx, y, 110);
            tbRin     = MakeBox(cx1, y, w, "10");
            lblRout   = MakeLabel("Внешн. радиус, мм", lx, y + 28, 110);
            tbRout    = MakeBox(cx1, y + 28, w, "40");
            lblTurns2 = MakeLabel("Витки", lx, y + 56, 110);
            tbTurns2  = MakeBox(cx1, y + 56, w, "5");
            Controls.Add(lblTurns); Controls.Add(tbTurns);
            Controls.Add(lblStep); Controls.Add(tbStep);
            Controls.Add(lblRin); Controls.Add(tbRin);
            Controls.Add(lblRout); Controls.Add(tbRout);
            Controls.Add(lblTurns2); Controls.Add(tbTurns2);
            y += 88;

            Controls.Add(MakeLabel("Направление:", lx, y, 100));
            cbDir = new ComboBox { Left = cx1, Top = y - 3, Width = w,
                DropDownStyle = ComboBoxStyle.DropDownList };
            cbDir.Items.AddRange(new object[] { "против часовой", "по часовой" });
            cbDir.SelectedIndex = 0;
            Controls.Add(cbDir);
            y += 30;

            Controls.Add(MakeLabel("Центр:", lx, y, 100));
            cbCursor = new CheckBox { Left = cx1, Top = y - 2, Width = w + 20,
                Text = "позиция курсора (Enter)", Checked = true };
            Controls.Add(cbCursor);
            y += 26;
            Controls.Add(MakeLabel("X, мм", lx, y, 40)); tbX = MakeBox(55, y, 60, "");
            Controls.Add(MakeLabel("Y, мм", 130, y, 40)); tbY = MakeBox(170, y, 60, "");
            y += 30;

            lblCenter = MakeLabel("Центр: —", lx, y, 270);
            Controls.Add(lblCenter);
            y += 22;

            Button btn = new Button { Left = lx, Top = y, Width = 274, Height = 34,
                Text = "Построить", BackColor = Color.FromArgb(0, 90, 160),
                ForeColor = Color.White };
            btn.Click += (s, e) => Build();
            Controls.Add(btn);
            AcceptButton = new Button { Visible = false };
            y += 42;

            lblStatus = MakeLabel("", lx, y, 276);
            Controls.Add(lblStatus);

            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            UpdateScheme();
        }

        TextBox tbTurns2;
        Label lblTurns2;

        Label MakeLabel(string t, int x, int y, int w)
        { return new Label { Text = t, Left = x, Top = y, Width = w, AutoSize = false }; }
        TextBox MakeBox(int x, int y, int w, string t)
        { return new TextBox { Left = x, Top = y, Width = w, Text = t }; }

        void UpdateScheme()
        {
            bool turnsStep = cbScheme.SelectedIndex == 0;
            lblTurns.Visible = tbTurns.Visible = turnsStep;
            lblStep.Visible = tbStep.Visible = turnsStep;
            lblRin.Visible = tbRin.Visible = !turnsStep;
            lblRout.Visible = tbRout.Visible = !turnsStep;
            lblTurns2.Visible = tbTurns2.Visible = !turnsStep;
        }

        void DockRight()
        {
            try
            {
                var procs = System.Diagnostics.Process.GetProcessesByName("Kompas");
                foreach (var p in procs)
                {
                    IntPtr h = p.MainWindowHandle;
                    if (h == IntPtr.Zero) continue;
                    RECT r;
                    if (!GetWindowRect(h, out r)) continue;
                    Location = new Point(r.right - Width - 6, r.top + 60);
                    return;
                }
            }
            catch (Exception) { }
        }

        double ParseD(TextBox tb, double def)
        {
            string s = (tb.Text ?? "").Trim().Replace(',', '.');
            double v;
            if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v))
                return v;
            return def;
        }

        public void FocusInput()
        {
            Activate();
            (cbScheme.SelectedIndex == 0 ? tbTurns : tbRin).Focus();
        }

        void Build()
        {
            try
            {
                object d2 = SpiralEngine.Doc2D(kompas5);
                if (d2 == null)
                {
                    lblStatus.Text = "Откройте чертеж КОМПАСа.";
                    return;
                }

                double cx, cy;
                if (cbCursor.Checked)
                {
                    // freshest чтение может «уйти» под панель; надёжнее —
                    // последняя позиция курсора, записанная опросом на чертеже
                    if (lastOk) { cx = lastCx; cy = lastCy; }
                    else if (SpiralEngine.CursorPos(d2, out cx, out cy)) { }
                    else if (!string.IsNullOrEmpty(tbX.Text.Trim()) &&
                             !string.IsNullOrEmpty(tbY.Text.Trim()))
                    { cx = ParseD(tbX, 0); cy = ParseD(tbY, 0); }
                    else
                    {
                        lblStatus.Text =
                            "Наведите курсор на чертеж (видно в строке «Центр») " +
                            "или задайте X/Y.";
                        return;
                    }
                }
                else
                {
                    cx = ParseD(tbX, 0); cy = ParseD(tbY, 0);
                }
                lblCenter.Text = string.Format("Центр: X={0:F2}  Y={1:F2}", cx, cy);

                int scheme = cbScheme.SelectedIndex == 0
                    ? SpiralEngine.SCHEME_TURNS_STEP : SpiralEngine.SCHEME_RADII;
                double turns = scheme == SpiralEngine.SCHEME_TURNS_STEP
                    ? ParseD(tbTurns, 3) : ParseD(tbTurns2, 5);
                double step = ParseD(tbStep, 5);
                double rin = ParseD(tbRin, 10), rout = ParseD(tbRout, 40);
                bool cw = cbDir.SelectedIndex == 1;

                int n = SpiralEngine.Build(kompas5, cx, cy, scheme, turns, step,
                    rin, rout, cw, 72);
                lblStatus.Text = string.Format(
                    "Построено: {0} отрезков (центр {1:F1} ; {2:F1}).", n, cx, cy);
                Library.Log("built n=" + n + " scheme=" + scheme +
                    " turns=" + turns + " step=" + step +
                    " rin=" + rin + " rout=" + rout + " cw=" + cw);
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Ошибка: " + ex.Message;
            }
        }
    }
}
