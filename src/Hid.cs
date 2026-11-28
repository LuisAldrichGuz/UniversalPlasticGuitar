using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace WiiGuitarLAGG
{
    // Busca controles de Wii conectados como dispositivos HID
    static class Hid
    {
        [StructLayout(LayoutKind.Sequential)]
        struct INTERFACE_DATA { public int cbSize; public Guid Clase; public int Flags; public IntPtr Reserved; }

        [DllImport("hid.dll")]
        static extern void HidD_GetHidGuid(out Guid g);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SetupDiGetClassDevs(ref Guid g, IntPtr enumerator, IntPtr hwnd, uint flags);
        [DllImport("setupapi.dll")]
        static extern bool SetupDiEnumDeviceInterfaces(IntPtr set, IntPtr dev, ref Guid g, uint index, ref INTERFACE_DATA data);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode)]
        static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set, ref INTERFACE_DATA data, IntPtr detail, int size, out int needed, IntPtr devInfo);
        [DllImport("setupapi.dll")]
        static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr sec, uint disposition, uint flags, IntPtr template);

        [DllImport("hid.dll", CharSet = CharSet.Unicode)]
        static extern bool HidD_GetSerialNumberString(SafeFileHandle h, System.Text.StringBuilder texto, int bytes);

        // En Bluetooth, el número de serie es la dirección del control. Devuelve 0 si no se puede leer.
        // Llamar solo cuando el control ya responde: con uno a medio conectar la consulta puede quedarse colgada.
        public static ulong Direccion(string path)
        {
            // conexión aparte, solo de consulta y sin modo asíncrono
            using (SafeFileHandle h = CreateFile(path, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
            {
                System.Text.StringBuilder sb = new System.Text.StringBuilder(128);
                if (h.IsInvalid || !HidD_GetSerialNumberString(h, sb, 254)) return 0;
                ulong v;
                string s = sb.ToString().Replace(":", "").Trim();
                return s.Length == 12 && ulong.TryParse(s, System.Globalization.NumberStyles.HexNumber, null, out v) ? v : 0;
            }
        }

        // lectura y escritura, compartido, en modo asíncrono
        public static SafeFileHandle Abrir(string path)
        {
            return CreateFile(path, 0xC0000000, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero);
        }

        public static List<string> Wiimotes()
        {
            List<string> res = new List<string>();
            Guid g;
            HidD_GetHidGuid(out g);
            IntPtr set = SetupDiGetClassDevs(ref g, IntPtr.Zero, IntPtr.Zero, 0x12);
            if (set == new IntPtr(-1)) return res;
            try
            {
                INTERFACE_DATA data = new INTERFACE_DATA();
                data.cbSize = Marshal.SizeOf(typeof(INTERFACE_DATA));
                for (uint i = 0; SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref g, i, ref data); i++)
                {
                    int needed;
                    SetupDiGetDeviceInterfaceDetail(set, ref data, IntPtr.Zero, 0, out needed, IntPtr.Zero);
                    if (needed <= 0) continue;
                    IntPtr buf = Marshal.AllocHGlobal(needed);
                    try
                    {
                        Marshal.WriteInt32(buf, IntPtr.Size == 8 ? 8 : 6);
                        if (SetupDiGetDeviceInterfaceDetail(set, ref data, buf, needed, out needed, IntPtr.Zero))
                        {
                            string path = Marshal.PtrToStringUni(IntPtr.Add(buf, 4));
                            string p = path.ToLowerInvariant();
                            if (p.Contains("057e_pid&0306") || p.Contains("057e_pid&0330")) res.Add(path);
                        }
                    }
                    finally { Marshal.FreeHGlobal(buf); }
                }
            }
            finally { SetupDiDestroyDeviceInfoList(set); }
            return res;
        }
    }
}
