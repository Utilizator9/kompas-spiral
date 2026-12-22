// KompasSpiral — построение спирали на 2D чертеже КОМПАС-3D (v22 и новее).
// Кнопка на панели инструментов -> панель свойств (справа) -> построение
// единым NURBS-сплайном (откат на отрезки) от позиции курсора или по X/Y.
using System;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Kompas6API5;

namespace KompasSpiral
{
    [ComVisible(true)]
    [Guid("9F4C1D77-52B8-4C6A-9E3D-4B7A2C8E55A1")]
    [ProgId("KompasSpiral.Library")]
    [ClassInterface(ClassInterfaceType.AutoDual)]
    public class Library : KompasLibrary.IKompasLibrary
    {
        static object kompas7;   // IApplication из InitLibrary

        // ---------- контракт библиотеки КОМПАС ----------
        [return: MarshalAs(UnmanagedType.BStr)]
        public string GetLibraryName()
        {
            Log("GetLibraryName (attach)");
            return "Спираль";
        }

        // ---------- IKompasLibrary (API7; панель/кнопка из XML-манифеста) ----------
        public int Version { get { return 1; } }
        public bool get_IsFunctionEnable(
                KompasLibrary.ksKompasLibraryFunctionEnum FunctionID)
        { return true; }
        public string LibraryName
            { [return: MarshalAs(UnmanagedType.BStr)] get { return "Спираль"; } }
        public string DisplayLibraryName
            { [return: MarshalAs(UnmanagedType.BStr)] get { return "Спираль"; } }
        public string LibraryHelpFile
            { [return: MarshalAs(UnmanagedType.BStr)] get { return ""; } }
        public int ProtectNumber { get { return 0; } }
        public bool IsOnApplication7 { get { return false; } }

        public bool InitLibrary(
                [In, MarshalAs(UnmanagedType.IDispatch)] object ApplicationInterface)
        {
            kompas7 = ApplicationInterface;
            Log("IKompasLibrary.InitLibrary ver=" + BuildVersion());
            return true;
        }

        bool KompasLibrary.IKompasLibrary.BeginUnloadLibrary()
        {
            kompas7 = null;
            return true;
        }

        int KompasLibrary.IKompasLibrary.RunLibraryCommand(
                [In] int Command, [In] int DemoMode)
        {
            Log("IKompasLibrary.RunLibraryCommand cmd=" + Command);
            if (Command == 2) { ShowAbout(); return 1; }
            if (Command != 1) return 0;
            object k = kompas7;
            if (k == null)
                try { k = Marshal.GetActiveObject("KOMPAS.Application.5"); }
                catch (Exception) { return 0; }
            // стандартная панель свойств КОМПАСа
            return PropPanel.Show(k) ? 1 : 0;
        }

        bool KompasLibrary.IKompasLibrary.FillLibraryMenu(
                KompasLibrary.IKompasLibraryMenu Menu)
        {
            Log("IKompasLibrary.FillLibraryMenu");
            if (Menu == null) return false;
            Menu.AddSubMenu("Спираль");
            Menu.AddMenuCommand(1, "Построить спираль...");
            Menu.AddMenuCommand(2, "О приложении...");
            Menu.EndSubMenu();
            return true;
        }

        bool KompasLibrary.IKompasLibrary.GetLibraryCommandState(
                [In] int Command, out bool Enable, out int Checked)
        {
            Enable = true; Checked = 0;
            return true;
        }

        string KompasLibrary.IKompasLibrary.GetDisableReason([In] int Command)
        { return string.Empty; }

        bool KompasLibrary.IKompasLibrary.FillContextPanel(object ContextPanel)
        { return false; }
        bool KompasLibrary.IKompasLibrary.ContextPanelStyleComboChanged(
                string StyleComboID, int styleType, int newValue)
        { return false; }
        object KompasLibrary.IKompasLibrary.GetKompasConverter() { return null; }
        bool KompasLibrary.IKompasLibrary.CreateMacroFromSample(int MacroReference)
        { return false; }

        // Вызов из нативной .rtw-обёртки (RtwLibrary.cpp -> IDispatch).
        // kompas — API5 KompasObject; comm: 1 = панель спирали, 2 = «О приложении».
        public void RunCommand(
                [In, MarshalAs(UnmanagedType.IDispatch)] object kompas,
                [In] int comm)
        {
            Log("RunCommand (rtw) comm=" + comm);
            if (comm == 2) { ShowAbout(); return; }
            if (comm != 1) return;
            object k = kompas != null ? kompas : kompas7;
            if (k == null)
                try { k = Marshal.GetActiveObject("KOMPAS.Application.5"); }
                catch (Exception) { Log("RunCommand: нет объекта КОМПАСа"); return; }
            PropPanel.Show(k);
        }

        internal static string BuildVersion()
        {
            try
            {
                return FileVersionInfo
                    .GetVersionInfo(Assembly.GetExecutingAssembly().Location)
                    .FileVersion;
            }
            catch (Exception) { return "?"; }
        }

        internal static void Log(string s)
        {
            try
            {
                string p = System.IO.Path.Combine(
                    System.IO.Path.GetTempPath(), "ks_spiral.log");
                // лог не должен расти бесконечно: при >256 КБ обрезаем начало
                System.IO.FileInfo fi = new System.IO.FileInfo(p);
                if (fi.Exists && fi.Length > 262144)
                    System.IO.File.WriteAllText(p, "");
                System.IO.File.AppendAllText(p,
                    DateTime.Now.ToString("HH:mm:ss.fff") + "  " + s + "\r\n");
            }
            catch (Exception) { }
        }

        static void ShowAbout()
        {
            try
            {
                MessageBox.Show(AboutText(), "О приложении",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        internal static string AboutText()
        {
            return "Спираль " + BuildVersion() +
                   " — построение спирали на 2D чертеже КОМПАС-3D (v22 и новее).\r\n\r\n" +
                   "Правообладатель: Солодилов А.Н. (Solodilov A.N.)\r\n" +
                   "https://github.com/Utilizator9\r\n\r\n" +
                   "Лицензия: PolyForm Noncommercial License 1.0.0.\r\n" +
                   "Открытый код с запретом коммерческого использования.\r\n" +
                   "https://polyformproject.org/licenses/noncommercial/1.0.0\r\n\r\n" +
                   "Исходный код: https://github.com/Utilizator9/kompas-spiral";
        }

        // ---------- самотест: построить спираль без GUI ----------
        // только DEBUG-сборка; в релизе не компилируются
#if DEBUG
        // selftest: TestBuild(cx, cy, scheme, turns, step, rin, rout, len,
        //                     starts, par, cw)
        [return: MarshalAs(UnmanagedType.BStr)]
        public string TestBuild(double cx, double cy, int scheme, double turns,
            double step, double rin, double rout, double len, int starts,
            int par, int cw)
        {
            object kompas;
            try { kompas = Marshal.GetActiveObject("KOMPAS.Application.5"); }
            catch (Exception ex) { return "no_running_kompas: " + ex.Message; }
            try
            {
                int cnt = SpiralEngine.Build(kompas, cx, cy, scheme, turns, step,
                    rin, rout, len, starts, par != 0, cw != 0);
                return "drawn=" + cnt + "; cx=" + cx + "; cy=" + cy;
            }
            catch (Exception ex) { return "build_failed: " + ex.Message; }
        }

        // диагностика: построение спирали тем же кодом, что и стандартная панель
        // (через interop: ActiveDocument2D/ksLineSeg/ksGetCursorPosition)
        [return: MarshalAs(UnmanagedType.BStr)]
        public string TestBuild7(
            [MarshalAs(UnmanagedType.BStr)] string dummy)
        {
            try
            {
                object k5 = Marshal.GetActiveObject("KOMPAS.Application.5");
                KompasObject kompas = (KompasObject)k5;
                ksDocument2D d2 = (ksDocument2D)kompas.ActiveDocument2D();
                if (d2 == null) return "нет 2D-документа";
                double b = 0.5, prevX = 0, prevY = 0;
                int made = 0;
                for (int i = 1; i <= 120; i++)
                {
                    double ph = 2 * Math.PI * 2 * i / 120;
                    double x = b * ph * Math.Cos(ph), y = b * ph * Math.Sin(ph);
                    d2.ksLineSeg(prevX, prevY, x, y, 1);
                    prevX = x; prevY = y; made++;
                }
                return "interop build ok segs=" + made;
            }
            catch (Exception ex) { return "interop build failed: " + ex.Message; }
        }

        // диагностика: состояние панели (видимость, рамка, заголовок)
        [return: MarshalAs(UnmanagedType.BStr)]
        public string TestPanelState()
        {
            var p = PropPanel.Inst;
            if (p == null) return "no panel";
            return p.State();
        }

        // диагностика: сменить вариант — должен прийти ChangeControlValue
        [return: MarshalAs(UnmanagedType.BStr)]
        public string TestSetScheme(int idx)
        {
            var p = PropPanel.Inst;
            if (p == null) return "no panel";
            try { p.SetScheme(idx); return "scheme=" + idx; }
            catch (Exception ex) { return "set failed: " + ex.Message; }
        }

        // диагностика: открыть стандартную панель свойств извне
        [return: MarshalAs(UnmanagedType.BStr)]
        public string TestPanel()
        {
            object k = kompas7;
            if (k == null)
                try { k = Marshal.GetActiveObject("KOMPAS.Application.5"); }
                catch (Exception ex) { return "no kompas: " + ex.Message; }
            bool ok = PropPanel.Show(k);
            return ok ? "panel ok" : "panel failed (см. лог)";
        }

        // диагностика: прочитать позицию курсора через тот же путь, что и форма
        [return: MarshalAs(UnmanagedType.BStr)]
        public string TestCursor()
        {
            object kompas;
            try { kompas = Marshal.GetActiveObject("KOMPAS.Application.5"); }
            catch (Exception ex) { return "no_running_kompas: " + ex.Message; }
            try
            {
                object d2 = SpiralEngine.Doc2D(kompas);
                if (d2 == null) return "no 2D doc";
                double x, y;
                bool ok = SpiralEngine.CursorPos(d2, out x, out y);
                string s1 = "OutLead: ok=" + ok + " x=" + x + " y=" + y;
                int id = Disp.NameId(d2, "ksGetCursorPosition");
                if (id == int.MinValue) id = 30;   // DISPID из Ks_TLB.h
                double dx, dy;
                bool ok2 = Disp.OutLead(d2, id, (int)0, out dx, out dy);
                s1 += " | t0: ok=" + ok2 + " x=" + dx + " y=" + dy + " id=" + id;
                return s1;
            }
            catch (Exception ex) { return "cursor_failed: " + ex.Message; }
        }
#endif

        // ---------- регистрация COM (HKCU) ----------
        [ComRegisterFunction]
        public static void RegisterKompasLib(Type t)
        {
            string rel = @"Software\Classes\CLSID\{" + t.GUID.ToString() + "}";
            foreach (var root in new[] {
                    Microsoft.Win32.Registry.LocalMachine,
                    Microsoft.Win32.Registry.CurrentUser })
            {
                try
                {
                    Microsoft.Win32.RegistryKey key = root.OpenSubKey(rel, true);
                    if (key == null) continue;
                    key.CreateSubKey("Kompas_Library");
                    Microsoft.Win32.RegistryKey ips =
                        key.OpenSubKey("InprocServer32", true);
                    if (ips != null)
                        ips.SetValue(null,
                            Environment.GetFolderPath(
                                Environment.SpecialFolder.System) + @"\mscoree.dll");
                    key.Close();
                    return;
                }
                catch (Exception) { }
            }
        }

        [ComUnregisterFunction]
        public static void UnregisterKompasLib(Type t)
        {
            string rel = @"Software\Classes\CLSID\{" + t.GUID.ToString() + "}";
            foreach (var root in new[] {
                    Microsoft.Win32.Registry.LocalMachine,
                    Microsoft.Win32.Registry.CurrentUser })
            {
                try
                {
                    Microsoft.Win32.RegistryKey key = root.OpenSubKey(rel, true);
                    if (key == null) continue;
                    key.DeleteSubKey("Kompas_Library", false);
                    key.Close();
                }
                catch (Exception) { }
            }
        }
    }
}
