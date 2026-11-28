using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace WiiGuitarLAGG
{
    // Enlaza el control sin PIN: en vez de autenticar, activa su servicio HID.
    static class Bluetooth
    {
        [StructLayout(LayoutKind.Sequential)]
        struct SYSTEMTIME { public ushort a, b, c, d, e, f, g, h; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct DEVICE_INFO
        {
            public uint dwSize;
            public ulong Address;
            public uint Clase;
            public int Connected;
            public int Remembered;
            public int Authenticated;
            public SYSTEMTIME LastSeen;
            public SYSTEMTIME LastUsed;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 248)]
            public string Name;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct SEARCH_PARAMS
        {
            public uint dwSize;
            public int Authenticated, Remembered, Unknown, Connected, Inquiry;
            public byte Timeout;
            public IntPtr Radio;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct RADIO_PARAMS { public uint dwSize; }

        [DllImport("bthprops.cpl", SetLastError = true)]
        static extern IntPtr BluetoothFindFirstRadio(ref RADIO_PARAMS p, out IntPtr radio);
        [DllImport("bthprops.cpl")]
        static extern bool BluetoothFindRadioClose(IntPtr find);
        [DllImport("bthprops.cpl", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern IntPtr BluetoothFindFirstDevice(ref SEARCH_PARAMS p, ref DEVICE_INFO info);
        [DllImport("bthprops.cpl", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool BluetoothFindNextDevice(IntPtr find, ref DEVICE_INFO info);
        [DllImport("bthprops.cpl")]
        static extern bool BluetoothFindDeviceClose(IntPtr find);
        [DllImport("bthprops.cpl")]
        static extern uint BluetoothRemoveDevice(ref ulong address);
        [DllImport("bthprops.cpl", CharSet = CharSet.Unicode)]
        static extern uint BluetoothSetServiceState(IntPtr radio, ref DEVICE_INFO info, ref Guid service, uint flags);
        [DllImport("kernel32.dll")]
        static extern bool CloseHandle(IntPtr h);

        public static void Enlazar(Action<string> log, Func<bool> yaConectado, Func<bool> cancelar)
        {
            RADIO_PARAMS rp = new RADIO_PARAMS();
            rp.dwSize = (uint)Marshal.SizeOf(typeof(RADIO_PARAMS));
            IntPtr radio;
            IntPtr findRadio = BluetoothFindFirstRadio(ref rp, out radio);
            if (findRadio == IntPtr.Zero) { log("No encuentro el Bluetooth. Enciéndelo en Windows."); return; }
            BluetoothFindRadioClose(findRadio);

            try
            {
                log("Buscando... presiona el botón ROJO (o 1 + 2) y repítelo si las luces se apagan.");
                Stopwatch reloj = Stopwatch.StartNew();
                while (reloj.Elapsed.TotalSeconds < 45 && !cancelar())
                {
                    if (yaConectado()) { log("¡Control enlazado!"); return; }

                    SEARCH_PARAMS sp = new SEARCH_PARAMS();
                    sp.dwSize = (uint)Marshal.SizeOf(typeof(SEARCH_PARAMS));
                    sp.Authenticated = sp.Remembered = sp.Unknown = sp.Connected = sp.Inquiry = 1;
                    sp.Timeout = 2;
                    sp.Radio = radio;

                    DEVICE_INFO info = new DEVICE_INFO();
                    info.dwSize = (uint)Marshal.SizeOf(typeof(DEVICE_INFO));
                    IntPtr find = BluetoothFindFirstDevice(ref sp, ref info);
                    if (find == IntPtr.Zero) { Thread.Sleep(500); continue; }
                    try
                    {
                        do
                        {
                            if (info.Name == null || !info.Name.StartsWith("Nintendo RVL-CNT")) continue;
                            if (info.Connected != 0) continue;
                            if (info.Remembered != 0)
                            {
                                ulong dir = info.Address;
                                BluetoothRemoveDevice(ref dir);
                                log("Quité un enlace viejo. Sigue presionando el botón.");
                                continue;
                            }
                            Guid hid = new Guid("00001124-0000-1000-8000-00805f9b34fb");
                            uint r = BluetoothSetServiceState(radio, ref info, ref hid, 1);
                            if (r == 0) { log("Enlazado sin PIN: " + info.Name + ". Conectando..."); Thread.Sleep(3000); }
                            else log("Windows no pudo enlazar (código " + r + "). Presiona el botón otra vez.");
                        }
                        while (BluetoothFindNextDevice(find, ref info));
                    }
                    finally { BluetoothFindDeviceClose(find); }
                }
                if (!cancelar()) log(yaConectado() ? "¡Control enlazado!" : "No apareció el control. Revisa las pilas e intenta otra vez.");
            }
            finally { CloseHandle(radio); }
        }
    }
}
