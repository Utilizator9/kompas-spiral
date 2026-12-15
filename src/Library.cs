// KompasSpiral — построение спирали на 2D чертеже КОМПАС-3D v22.
// Кнопка на панели инструментов -> окно параметров (справа) -> построение
// полилинией (отрезки) от текущей позиции курсора или по X/Y.
using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace KompasSpiral
{
    [ComVisible(true)]
    [Guid("9F4C1D77-52B8-4C6A-9E3D-4B7A2C8E55A1")]
    [ProgId("KompasSpiral.Library")]
    [ClassInterface(ClassInterfaceType.AutoDual)]
    public class Library : KompasLibrary.IKompasLibrary
    {
        static SpiralForm form;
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
            Log("IKompasLibrary.InitLibrary");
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
            if (k != null)
                try { k = Marshal.GetActiveObject("KOMPAS.Application.5"); }
                catch (Exception) { }
            if (k == null)
                try { k = Marshal.GetActiveObject("KOMPAS.Application.5"); }
                catch (Exception) { return 0; }
            ShowForm(k);
            return 1;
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

        internal static void Log(string s)
        {
            try
            {
                string p = System.IO.Path.Combine(
                    System.IO.Path.GetTempPath(), "ks_spiral.log");
                System.IO.File.AppendAllText(p,
                    DateTime.Now.ToString("HH:mm:ss.fff") + "  " + s + "\r\n");
            }
            catch (Exception) { }
        }

        static void ShowForm(object kompas)
        {
            if (form != null && !form.IsDisposed) { form.FocusInput(); return; }
            try
            {
                form = new SpiralForm(kompas);
                form.Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Спираль: " + ex.Message, "Ошибка");
            }
        }

        static void ShowAbout()
        {
            try
            {
                if (form != null && !form.IsDisposed) { form.Show(); form.FocusInput(); }
                else ShowFormSafe();
                MessageBox.Show(AboutText(), "О приложении",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }
        static void ShowFormSafe()
        {
            object k = kompas7;
            if (k == null)
                try { k = Marshal.GetActiveObject("KOMPAS.Application.5"); }
                catch (Exception) { }
            ShowForm(k ?? new object());
        }

        internal static string AboutText()
        {
            return "Спираль — построение спирали на 2D чертеже КОМПАС-3D v22.\r\n\r\n" +
                   "Правообладатель: Солодилов А.Н. (Solodilov A.N.)\r\n" +
                   "https://github.com/Utilizator9\r\n\r\n" +
                   "Лицензия: PolyForm Noncommercial License 1.0.0.\r\n" +
                   "Открытый код с запретом коммерческого использования.\r\n" +
                   "https://polyformproject.org/licenses/noncommercial/1.0.0\r\n\r\n" +
                   "Исходный код: https://github.com/Utilizator9/kompas-spiral";
        }

        // ---------- самотест: построить спираль без GUI ----------
        // selftest: TestBuild(cx, cy, scheme, n, step, rin, rout, cw, segsPerTurn)
        [return: MarshalAs(UnmanagedType.BStr)]
        public string TestBuild(double cx, double cy, int scheme, double n,
            double step, double rin, double rout, int cw, int segPerTurn)
        {
            object kompas;
            try { kompas = Marshal.GetActiveObject("KOMPAS.Application.5"); }
            catch (Exception ex) { return "no_running_kompas: " + ex.Message; }
            try
            {
                int cnt = SpiralEngine.Build(kompas, cx, cy, scheme, n, step,
                    rin, rout, cw != 0, segPerTurn);
                return "drawn=" + cnt + "; cx=" + cx + "; cy=" + cy;
            }
            catch (Exception ex) { return "build_failed: " + ex.Message; }
        }

        // диагностика: открыть панель извне (для проверки UI без КОМПАСа)
        public void OpenForm() { ShowFormSafe(); }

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
