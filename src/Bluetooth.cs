using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace UniversalPlasticGuitar
{
    // Enlaza, apaga y olvida controles de Wii. El usuario no escribe ningún PIN: el control espera
    // como clave los 6 bytes de una dirección Bluetooth (método que también usa WiitarThing).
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

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct RADIO_INFO
        {
            public uint dwSize;
            public ulong Address;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 248)]
            public string Name;
            public uint Clase;
            public ushort Subversion, Fabricante;
        }

        [DllImport("bthprops.cpl", CharSet = CharSet.Unicode)]
        static extern uint BluetoothGetRadioInfo(IntPtr radio, ref RADIO_INFO info);
        [DllImport("bthprops.cpl", CharSet = CharSet.Unicode)]
        static extern uint BluetoothAuthenticateDevice(IntPtr ventana, IntPtr radio, ref DEVICE_INFO info,
                                                       [In] char[] clave, uint largo);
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
        static extern uint BluetoothEnumerateInstalledServices(IntPtr radio, ref DEVICE_INFO info, ref uint cuantos, [Out] Guid[] servicios);
        [DllImport("bthprops.cpl", CharSet = CharSet.Unicode)]
        static extern uint BluetoothSetServiceState(IntPtr radio, ref DEVICE_INFO info, ref Guid service, uint flags);
        [DllImport("kernel32.dll")]
        static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool DeviceIoControl(IntPtr dispositivo, uint codigo, ref ulong entrada, int tamEntrada,
                                           IntPtr salida, int tamSalida, out int devueltos, IntPtr overlapped);
        const uint IOCTL_BTH_DISCONNECT_DEVICE = 0x41000C;

        static IntPtr AbrirRadio()
        {
            RADIO_PARAMS rp = new RADIO_PARAMS();
            rp.dwSize = (uint)Marshal.SizeOf(typeof(RADIO_PARAMS));
            IntPtr radio;
            IntPtr find = BluetoothFindFirstRadio(ref rp, out radio);
            if (find == IntPtr.Zero) return IntPtr.Zero;
            BluetoothFindRadioClose(find);
            return radio;
        }

        // controles de Wii que Windows conoce; con buscar=true además sale a buscar nuevos
        static List<DEVICE_INFO> Controles(IntPtr radio, bool buscar)
        {
            List<DEVICE_INFO> res = new List<DEVICE_INFO>();
            SEARCH_PARAMS sp = new SEARCH_PARAMS();
            sp.dwSize = (uint)Marshal.SizeOf(typeof(SEARCH_PARAMS));
            sp.Authenticated = sp.Remembered = sp.Connected = 1;
            sp.Unknown = sp.Inquiry = buscar ? 1 : 0;
            sp.Timeout = 2;
            sp.Radio = radio;

            DEVICE_INFO info = new DEVICE_INFO();
            info.dwSize = (uint)Marshal.SizeOf(typeof(DEVICE_INFO));
            IntPtr find = BluetoothFindFirstDevice(ref sp, ref info);
            if (find == IntPtr.Zero) return res;
            try
            {
                do { if (info.Name != null && info.Name.StartsWith("Nintendo RVL-CNT")) res.Add(info); }
                while (BluetoothFindNextDevice(find, ref info));
            }
            finally { BluetoothFindDeviceClose(find); }
            return res;
        }

        static bool Desconectar(IntPtr radio, ulong direccion)
        {
            int devueltos;
            return DeviceIoControl(radio, IOCTL_BTH_DISCONNECT_DEVICE, ref direccion, 8, IntPtr.Zero, 0, out devueltos, IntPtr.Zero);
        }

        // Corta la conexión Bluetooth de los controles de Wii; al perderla, se apagan.
        // solo: dirección de un control concreto, o 0 para todos.
        public static bool Apagar(ulong solo)
        {
            IntPtr radio = AbrirRadio();
            if (radio == IntPtr.Zero) return false;
            bool apagado = false;
            try
            {
                foreach (DEVICE_INFO c in Controles(radio, false))
                {
                    if (c.Connected == 0 || (solo != 0 && c.Address != solo)) continue;
                    ulong dir = c.Address;
                    if (Desconectar(radio, dir) || BluetoothRemoveDevice(ref dir) == 0) apagado = true; // plan B: quitar el enlace
                }
            }
            finally { CloseHandle(radio); }
            return apagado;
        }

        // Borra de Windows los enlaces de controles de Wii. todos=false respeta los que están conectados.
        public static int Olvidar(bool todos)
        {
            IntPtr radio = AbrirRadio();
            if (radio == IntPtr.Zero) return 0;
            int borrados = 0;
            try
            {
                foreach (DEVICE_INFO c in Controles(radio, false))
                {
                    if (c.Connected != 0 && !todos) continue;
                    ulong dir = c.Address;
                    if (c.Connected != 0) Desconectar(radio, dir);
                    if (BluetoothRemoveDevice(ref dir) == 0) borrados++;
                }
            }
            finally { CloseHandle(radio); }
            return borrados;
        }

        // la clave son los 6 bytes de la dirección, del menos al más significativo
        static char[] Clave(ulong direccion)
        {
            char[] clave = new char[6];
            for (int i = 0; i < 6; i++) clave[i] = (char)((direccion >> (8 * i)) & 0xFF);
            return clave;
        }

        // Autentica y activa el servicio HID. Devuelve null si salió bien, o la explicación del fallo.
        static string Emparejar(IntPtr radio, DEVICE_INFO info, Action<string> log)
        {
            RADIO_INFO propia = new RADIO_INFO();
            propia.dwSize = (uint)Marshal.SizeOf(typeof(RADIO_INFO));
            uint r = BluetoothGetRadioInfo(radio, ref propia);
            if (r != 0) return L.T("no pude leer el adaptador Bluetooth (código ", "could not read the Bluetooth adapter (code ") + r + ")";

            // botón rojo: clave = dirección de la PC. Botones 1 + 2: clave = dirección del control
            DEVICE_INFO copia = info;
            uint autRojo = BluetoothAuthenticateDevice(IntPtr.Zero, radio, ref copia, Clave(propia.Address), 6);
            uint aut = autRojo;
            if (aut != 0 && aut != 259) // 259: ya estaba autenticado
            {
                copia = info;
                aut = BluetoothAuthenticateDevice(IntPtr.Zero, radio, ref copia, Clave(info.Address), 6);
            }
            log(L.T("Clave automática: botón rojo = ", "Automatic key: red button = ") + autRojo + (autRojo == aut ? "" : ", 1 + 2 = " + aut)
                + L.T(" (0 es correcto).", " (0 is good)."));
            if (aut != 0 && aut != 259)
                return L.T("el control no aceptó la clave, códigos ", "the remote rejected the key, codes ") + autRojo + " / " + aut;

            Guid hid = new Guid("00001124-0000-1000-8000-00805f9b34fb");
            Guid[] servicios = new Guid[16];
            uint cuantos = 16;
            uint enumerar = BluetoothEnumerateInstalledServices(radio, ref copia, ref cuantos, servicios);
            if (enumerar == 0 && Array.IndexOf(servicios, hid, 0, (int)Math.Min(cuantos, 16u)) >= 0) return null;

            uint activar = BluetoothSetServiceState(radio, ref copia, ref hid, 1);
            if (activar == 87) // ya figuraba activado: se apaga y se vuelve a activar
            {
                BluetoothSetServiceState(radio, ref copia, ref hid, 0);
                activar = BluetoothSetServiceState(radio, ref copia, ref hid, 1);
            }
            if (activar == 0) return null;
            return L.T("clave ", "key ") + autRojo + "/" + aut + L.T(", servicios ", ", services ") + enumerar + L.T(", activar ", ", enable ") + activar;
        }

        static string Enlazado() { return L.T("¡Control enlazado!", "Remote paired!"); }

        // Enlaza un control más: termina cuando aumenta la cantidad de controles que responden
        // pausar(true) pide no tocar el control mientras se está enlazando
        public static void Enlazar(Action<string> log, Func<int> conectados, Func<bool> cancelar, Action<bool> pausar)
        {
            IntPtr radio = AbrirRadio();
            if (radio == IntPtr.Zero) { log(L.T("No encuentro el Bluetooth. Enciéndelo en Windows.", "Could not find Bluetooth. Turn it on in Windows.")); return; }
            try
            {
                int antes = conectados();
                // sin ninguno respondiendo, cualquier enlace guardado es basura: se empieza de cero
                int borrados = Olvidar(antes == 0);
                if (borrados > 0) log(L.T("Borré " + borrados + " enlace(s) viejo(s).", "Removed " + borrados + " old pairing(s)."));

                log(L.T("Buscando... presiona el botón ROJO (o 1 + 2) y repítelo si las luces se apagan.",
                        "Searching... press the RED button (or 1 + 2) again if the lights turn off."));
                Stopwatch reloj = Stopwatch.StartNew();
                while (reloj.Elapsed.TotalSeconds < 60 && !cancelar())
                {
                    if (conectados() > antes) { log(Enlazado()); return; }

                    foreach (DEVICE_INFO encontrado in Controles(radio, true))
                    {
                        DEVICE_INFO info = encontrado;
                        if (info.Connected != 0) continue;
                        if (info.Remembered != 0)
                        {
                            ulong vieja = info.Address;
                            BluetoothRemoveDevice(ref vieja);
                            continue;
                        }

                        log(L.T("Encontrado: " + info.Name + ". Enlazando...", "Found: " + info.Name + ". Pairing..."));
                        string fallo;
                        pausar(true);
                        try { fallo = Emparejar(radio, info, log); }
                        finally { pausar(false); }
                        if (fallo != null)
                        {
                            ulong mala = info.Address;
                            BluetoothRemoveDevice(ref mala);
                            log(L.T("No se pudo enlazar (", "Could not pair (") + fallo + L.T("). Presiona el botón rojo otra vez.", "). Press the red button again."));
                            break;
                        }
                        log(L.T("Enlazado. Esperando que responda...", "Paired. Waiting for it to answer..."));
                        Stopwatch espera = Stopwatch.StartNew();
                        while (espera.Elapsed.TotalSeconds < 25 && !cancelar())
                        {
                            if (conectados() > antes) { log(Enlazado()); return; }
                            Thread.Sleep(200);
                        }
                        // si Windows lo ve conectado se conserva; si no, se borra para empezar limpio
                        bool sigue = Controles(radio, false).Exists(c => c.Address == info.Address && c.Connected != 0);
                        if (!sigue) { ulong dir = info.Address; BluetoothRemoveDevice(ref dir); }
                        log(L.T("No respondió. Reintento: presiona el botón rojo otra vez.", "No answer. Retrying: press the red button again."));
                        break;
                    }
                    Thread.Sleep(300);
                }
                if (!cancelar()) log(conectados() > antes ? Enlazado()
                    : L.T("No apareció. Revisa las pilas, pulsa Borrar y vuelve a intentar.",
                          "It did not show up (could not find it). Check the batteries, remove pairings and try again."));
            }
            finally { CloseHandle(radio); }
        }
    }
}
