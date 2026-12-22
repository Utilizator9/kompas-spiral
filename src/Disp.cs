// IDispatch::Invoke по memid из tlb (путь, который реально работает с КОМПАСом:
// GetIDsOfNames на QI-указателях возвращает DISP_E_UNKNOWNNAME, memid — ок).
// Здесь только то, что нужно «Спирали»: NameId, OutLead, LCall (+ Invoke-механика
// для них). Полный набор хелперов — в kompas-text-search.
using System;
using System.Reflection;
using System.Runtime.InteropServices;

namespace KompasSpiral
{
    public static class Disp
    {
        public const ushort METHOD = 1;
        static readonly Guid IID_IDISPATCH = new Guid("00020400-0000-0000-C000-000000000046");
        const int VAR_SIZE = 24; // VARIANT на x64

        [ComImport, Guid("00020400-0000-0000-C000-000000000046"),
         InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDisp
        {
            [PreserveSig] int GetTypeInfoCount(out uint pcTInfo);
            void GetTypeInfo(uint iTInfo, uint lcid, out IntPtr ppTInfo);
            void GetIDsOfNames([In] ref Guid rgiid,
                [In, MarshalAs(UnmanagedType.LPWStr)] string[] rgszNames,
                uint cNames, uint lcid, IntPtr rgDispId);
            [PreserveSig] int Invoke(int dispIdMember, [In] ref Guid riid,
                uint lcid, ushort wFlags, ref DISPPARAMS pDispParams,
                [Out, MarshalAs(UnmanagedType.Struct)] out object pVarResult,
                IntPtr pExcepInfo, IntPtr puArgErr);
        }

        [StructLayout(LayoutKind.Sequential)]
        struct DISPPARAMS
        {
            public IntPtr rgvarg;
            public IntPtr rgdispidNamedArgs;
            public int cArgs;
            public int cNamedArgs;
        }

        [DllImport("oleaut32.dll", PreserveSig = false)]
        static extern void VariantClear(IntPtr pvarg);

        // DISPID метода по имени через GetIDsOfNames (для объектов API5 это работает)
        public static int NameId(object com, string name)
        {
            if (com == null) return int.MinValue;
            IntPtr unk = IntPtr.Zero, pdisp = IntPtr.Zero, pid = IntPtr.Zero;
            try
            {
                unk = Marshal.GetIUnknownForObject(com);
                Guid g = IID_IDISPATCH;
                if (Marshal.QueryInterface(unk, ref g, out pdisp) != 0) return int.MinValue;
                IDisp d = (IDisp)Marshal.GetTypedObjectForIUnknown(pdisp, typeof(IDisp));
                pid = Marshal.AllocHGlobal(4);
                Marshal.WriteInt32(pid, -1);
                Guid nullg = Guid.Empty;
                string[] nm = new string[] { name };
                d.GetIDsOfNames(ref nullg, nm, 1, 0, pid);
                return Marshal.ReadInt32(pid);
            }
            catch (Exception) { return int.MinValue; }
            finally
            {
                if (pid != IntPtr.Zero) Marshal.FreeHGlobal(pid);
                if (pdisp != IntPtr.Zero) Marshal.Release(pdisp);
                if (unk != IntPtr.Zero) Marshal.Release(unk);
            }
        }

        // Вызов метода, у которого ДВА out-double объявлены ПЕРВЫМИ аргументами,
        // а одиночный in — последним: F(double* x, double* y, long type).
        // (ksGetCursorPosition — ауты через VT_R8|VT_BYREF, InvokeMember их теряет.)
        public static bool OutLead(object com, int memid, object typeArg,
            out double x, out double y)
        {
            x = y = 0;
            if (com == null || memid == int.MinValue) return false;
            IntPtr unk = IntPtr.Zero, pdisp = IntPtr.Zero, rgvarg = IntPtr.Zero;
            IntPtr px = Marshal.AllocHGlobal(8), py = Marshal.AllocHGlobal(8);
            try
            {
                unk = Marshal.GetIUnknownForObject(com);
                Guid g = IID_IDISPATCH;
                if (Marshal.QueryInterface(unk, ref g, out pdisp) != 0) return false;
                IDisp d = (IDisp)Marshal.GetTypedObjectForIUnknown(pdisp, typeof(IDisp));
                DISPPARAMS dp = new DISPPARAMS();
                rgvarg = Marshal.AllocHGlobal(3 * VAR_SIZE);
                // reverse order: index0 = последний объявленный (type),
                // index1 = y, index2 = x
                Marshal.GetNativeVariantForObject(typeArg, rgvarg);
                for (int b = 0; b < VAR_SIZE; b++)
                {
                    Marshal.WriteByte((IntPtr)((long)rgvarg + VAR_SIZE + b), 0);
                    Marshal.WriteByte((IntPtr)((long)rgvarg + 2 * VAR_SIZE + b), 0);
                }
                Marshal.WriteInt16((IntPtr)((long)rgvarg + VAR_SIZE), 0x4005);
                Marshal.WriteIntPtr((IntPtr)((long)rgvarg + VAR_SIZE), 8, py);
                Marshal.WriteInt16((IntPtr)((long)rgvarg + 2 * VAR_SIZE), 0x4005);
                Marshal.WriteIntPtr((IntPtr)((long)rgvarg + 2 * VAR_SIZE), 8, px);
                dp.rgvarg = rgvarg; dp.cArgs = 3;
                object result; Guid nullg = Guid.Empty;
                int hr = d.Invoke(memid, ref nullg, 0, METHOD, dp,
                    out result, IntPtr.Zero, IntPtr.Zero);
                if (hr != 0) return false;
                if (result != null)
                    try { if (Convert.ToInt32(result) == 0) return false; }
                    catch (Exception) { }
                x = BitConverter.Int64BitsToDouble(Marshal.ReadInt64(px));
                y = BitConverter.Int64BitsToDouble(Marshal.ReadInt64(py));
                return true;
            }
            catch (Exception) { return false; }
            finally
            {
                if (rgvarg != IntPtr.Zero)
                {
                    try { VariantClear(rgvarg); } catch (Exception) { }
                    Marshal.FreeHGlobal(rgvarg);
                }
                Marshal.FreeHGlobal(px); Marshal.FreeHGlobal(py);
                if (pdisp != IntPtr.Zero) Marshal.Release(pdisp);
                if (unk != IntPtr.Zero) Marshal.Release(unk);
            }
        }

        // late-bound через IDispatch default (работает для KompasObject API5)
        public static object LCall(object o, string name, params object[] args)
        {
            if (o == null) return null;
            try { return o.GetType().InvokeMember(name,
                BindingFlags.InvokeMethod, null, o, args); }
            catch (Exception) { return null; }
        }
    }
}
