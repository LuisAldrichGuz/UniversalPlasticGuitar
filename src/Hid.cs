using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32.SafeHandles;

namespace UniversalPlasticGuitar
{
    // Dispositivos HID y USB conectados a la PC
    static class Hid
    {
        [StructLayout(LayoutKind.Sequential)]
        struct INTERFACE_DATA { public int cbSize; public Guid Clase; public int Flags; public IntPtr Reserved; }
        [StructLayout(LayoutKind.Sequential)]
        struct DEVINFO { public int cbSize; public Guid Clase; public int Instancia; public IntPtr Reserved; }
        [StructLayout(LayoutKind.Sequential)]
        struct ATRIBUTOS { public int Size; public ushort Vid, Pid, Version; }
        [StructLayout(LayoutKind.Sequential)]
        struct CAPS
        {
            public ushort Usage, UsagePage, Entrada, Salida, Caracteristica;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 27)] public ushort[] Resto;
        }

        [DllImport("hid.dll")]
        static extern void HidD_GetHidGuid(out Guid g);
        [DllImport("hid.dll")]
        static extern bool HidD_GetAttributes(SafeFileHandle h, ref ATRIBUTOS a);
        [DllImport("hid.dll")]
        static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr datos);
        [DllImport("hid.dll")]
        static extern bool HidD_FreePreparsedData(IntPtr datos);
        [DllImport("hid.dll")]
        static extern int HidP_GetCaps(IntPtr datos, out CAPS caps);
        [DllImport("hid.dll", CharSet = CharSet.Unicode)]
        static extern bool HidD_GetSerialNumberString(SafeFileHandle h, StringBuilder texto, int bytes);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr SetupDiGetClassDevs(ref Guid g, IntPtr enumerator, IntPtr hwnd, uint flags);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, EntryPoint = "SetupDiGetClassDevsW")]
        static extern IntPtr SetupDiGetClassDevsPorBus(IntPtr guid, string enumerator, IntPtr hwnd, uint flags);
        [DllImport("setupapi.dll")]
        static extern bool SetupDiEnumDeviceInterfaces(IntPtr set, IntPtr dev, ref Guid g, uint index, ref INTERFACE_DATA data);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode)]
        static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set, ref INTERFACE_DATA data, IntPtr detail, int size, out int needed, IntPtr devInfo);
        [DllImport("setupapi.dll")]
        static extern bool SetupDiEnumDeviceInfo(IntPtr set, uint index, ref DEVINFO data);
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode)]
        static extern bool SetupDiGetDeviceInstanceId(IntPtr set, ref DEVINFO data, StringBuilder id, int size, out int needed);
        [DllImport("setupapi.dll")]
        static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr sec, uint disposition, uint flags, IntPtr template);

        // conexión solo de consulta y sin modo asíncrono
        static SafeFileHandle Consultar(string path) { return CreateFile(path, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero); }

        // lectura y escritura, compartido, en modo asíncrono
        public static SafeFileHandle Abrir(string path)
        {
            return CreateFile(path, 0xC0000000, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero);
        }

        // En Bluetooth, el número de serie es la dirección del control. Devuelve 0 si no se puede leer.
        // Llamar solo cuando el control ya responde: con uno a medio conectar la consulta puede quedarse colgada.
        public static ulong Direccion(string path)
        {
            using (SafeFileHandle h = Consultar(path))
            {
                StringBuilder sb = new StringBuilder(128);
                if (h.IsInvalid || !HidD_GetSerialNumberString(h, sb, 254)) return 0;
                ulong v;
                string s = sb.ToString().Replace(":", "").Trim();
                return s.Length == 12 && ulong.TryParse(s, System.Globalization.NumberStyles.HexNumber, null, out v) ? v : 0;
            }
        }

        public static int Revision(string path)
        {
            using (SafeFileHandle h = Consultar(path))
            {
                ATRIBUTOS a = new ATRIBUTOS();
                a.Size = Marshal.SizeOf(typeof(ATRIBUTOS));
                return !h.IsInvalid && HidD_GetAttributes(h, ref a) ? a.Version : 0;
            }
        }

        // mando, guitarra o batería (página de escritorio genérico: joystick o gamepad)
        public static bool EsDeJuego(string path)
        {
            using (SafeFileHandle h = Consultar(path))
            {
                IntPtr datos;
                if (h.IsInvalid || !HidD_GetPreparsedData(h, out datos)) return false;
                try
                {
                    CAPS c;
                    return HidP_GetCaps(datos, out c) == 0x110000 && c.UsagePage == 1 && (c.Usage == 4 || c.Usage == 5);
                }
                finally { HidD_FreePreparsedData(datos); }
            }
        }

        // largo en bytes de los informes de entrada y salida
        public static bool Tamanos(string path, out int entrada, out int salida)
        {
            entrada = salida = 0;
            using (SafeFileHandle h = Consultar(path))
            {
                IntPtr datos;
                if (h.IsInvalid || !HidD_GetPreparsedData(h, out datos)) return false;
                try
                {
                    CAPS c;
                    if (HidP_GetCaps(datos, out c) != 0x110000) return false; // HIDP_STATUS_SUCCESS
                    entrada = c.Entrada;
                    salida = c.Salida;
                    return true;
                }
                finally { HidD_FreePreparsedData(datos); }
            }
        }

        static readonly Regex vidPid = new Regex(@"vid(?:_|&(?:000[12]|0[12])?)([0-9a-f]{4}).*?pid[_&]([0-9a-f]{4})", RegexOptions.IgnoreCase);

        public static bool VidPid(string path, out int vid, out int pid)
        {
            vid = pid = 0;
            Match m = vidPid.Match(path);
            if (!m.Success) return false;
            vid = Convert.ToInt32(m.Groups[1].Value, 16);
            pid = Convert.ToInt32(m.Groups[2].Value, 16);
            return true;
        }

        public static bool EsWiimote(int vid, int pid) { return vid == 0x057E && (pid == 0x0306 || pid == 0x0330); }

        // rutas de todos los dispositivos HID presentes
        public static List<string> Rutas()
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
                            res.Add(Marshal.PtrToStringUni(IntPtr.Add(buf, 4)));
                    }
                    finally { Marshal.FreeHGlobal(buf); }
                }
            }
            finally { SetupDiDestroyDeviceInfoList(set); }
            return res;
        }

        // primer dispositivo USB presente cuyo identificador contenga alguno de los textos, o null
        public static string UsbPresente(string[] ids)
        {
            IntPtr set = SetupDiGetClassDevsPorBus(IntPtr.Zero, "USB", IntPtr.Zero, 0x6); // presentes, de cualquier clase
            if (set == new IntPtr(-1)) return null;
            try
            {
                DEVINFO d = new DEVINFO();
                d.cbSize = Marshal.SizeOf(typeof(DEVINFO));
                StringBuilder sb = new StringBuilder(400);
                for (uint i = 0; SetupDiEnumDeviceInfo(set, i, ref d); i++)
                {
                    int needed;
                    if (!SetupDiGetDeviceInstanceId(set, ref d, sb, sb.Capacity, out needed)) continue;
                    string id = sb.ToString().ToUpperInvariant();
                    foreach (string buscado in ids) if (id.Contains(buscado)) return id;
                }
                return null;
            }
            finally { SetupDiDestroyDeviceInfoList(set); }
        }
    }
}
