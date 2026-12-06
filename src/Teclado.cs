using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace UniversalPlasticGuitar
{
    // Convierte la guitarra en pulsaciones de teclado.
    // Cada tecla se guarda como código de posición física (scan code) + 0x100 si es "extendida".
    class Teclado
    {
        public const int Total = 13;

        public static string Accion(int i)
        {
            switch (i)
            {
                case 0: return L.T("Verde", "Green");
                case 1: return L.T("Rojo", "Red");
                case 2: return L.T("Amarillo", "Yellow");
                case 3: return L.T("Azul", "Blue");
                case 4: return L.T("Naranja", "Orange");
                case 5: return L.T("Rasgueo arriba", "Strum up");
                case 6: return L.T("Rasgueo abajo", "Strum down");
                case 7: return "Start (+)";
                case 8: return "Star Power (−)";
                case 9: return "Whammy";
                case 10: return L.T("Joystick izquierda", "Stick left");
                case 11: return L.T("Joystick derecha", "Stick right");
                default: return L.T("Pedal de batería", "Drum kick pedal");
            }
        }

        // A S J K L, flechas arriba/abajo, Enter, H, ;, flechas izquierda/derecha, Espacio (las de Clone Hero)
        public static readonly int[] PorDefecto = { 0x1E, 0x1F, 0x24, 0x25, 0x26, 0x148, 0x150, 0x1C, 0x23, 0x27, 0x14B, 0x14D, 0x39 };

        static readonly string[] Juegos = { "Clone Hero", "YARG" };

        [StructLayout(LayoutKind.Sequential)]
        struct KEYBDINPUT { public ushort Vk, Scan; public uint Flags, Time; public IntPtr Extra; }

        [StructLayout(LayoutKind.Explicit, Size = 40)] // tamaño de INPUT en 64 bits
        struct INPUT { [FieldOffset(0)] public uint Type; [FieldOffset(8)] public KEYBDINPUT Key; }

        [DllImport("user32.dll", SetLastError = true)]
        static extern uint SendInput(uint n, INPUT[] inputs, int size);
        [DllImport("user32.dll")]
        static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")]
        static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetKeyNameText(int lParam, StringBuilder texto, int max);
        [DllImport("user32.dll")]
        static extern uint MapVirtualKey(uint codigo, uint tipo);

        // Clone Hero trae el whammy en ";". En teclados como el latino esa tecla está en otro lugar
        // (en la posición 0x27 queda la Ñ), así que con la tecla original se envían ambas posiciones.
        const int PosicionPuntoYComa = 0x27;
        readonly int puntoYComaLocal = (int)MapVirtualKey(0xBA, 0);

        readonly object candado = new object();
        readonly int[] teclas;
        readonly int[] abajo = new int[13]; // código que está presionado (0 = ninguno)
        uint ultimoPid;
        bool esJuego;

        public Teclado(int[] iniciales) { teclas = (int[])iniciales.Clone(); }

        public int Tecla(int i) { return teclas[i]; }

        public void Cambiar(int i, int codigo)
        {
            lock (candado) { Poner(i, false); teclas[i] = codigo; }
        }

        public static string Nombre(int codigo)
        {
            switch (codigo)
            {
                case 0x148: return "↑";
                case 0x150: return "↓";
                case 0x14B: return "←";
                case 0x14D: return "→";
                case 0x1C: return "Enter";
                case 0x39: return L.T("Espacio", "Space");
                case PosicionPuntoYComa: return ";";
            }
            StringBuilder sb = new StringBuilder(32);
            int lParam = ((codigo & 0xFF) << 16) | ((codigo & 0x100) != 0 ? 1 << 24 : 0);
            if (GetKeyNameText(lParam, sb, sb.Capacity) <= 0) return "#" + codigo.ToString("X");
            string s = sb.ToString();
            if (s.Length == 1) return s.ToUpper();
            return s.Substring(0, 1).ToUpper() + s.Substring(1).ToLower();
        }

        bool JuegoAlFrente()
        {
            uint pid;
            GetWindowThreadProcessId(GetForegroundWindow(), out pid);
            if (pid != ultimoPid)
            {
                ultimoPid = pid;
                try { esJuego = Array.IndexOf(Juegos, Process.GetProcessById((int)pid).ProcessName) >= 0; }
                catch (Exception) { esJuego = false; }
            }
            return esJuego;
        }

        public void Aplicar(Estado e)
        {
            lock (candado)
            {
                // fuera del juego se sueltan todas, para no escribir en otras ventanas
                bool activo = JuegoAlFrente();
                bool[] quiero =
                {
                    e.Verde, e.Rojo, e.Amarillo, e.Azul, e.Naranja, e.Sube, e.Baja, e.Mas,
                    e.Menos || e.Inclinada, e.Whammy > 30,
                    e.StickX < (e.Tipo == Instrumento.Bateria ? 16 : 14), e.StickX > (e.Tipo == Instrumento.Bateria ? 48 : 50), e.Pedal
                };
                for (int i = 0; i < quiero.Length; i++) Poner(i, activo && quiero[i]);
            }
        }

        public void Soltar()
        {
            lock (candado) for (int i = 0; i < abajo.Length; i++) Poner(i, false);
        }

        void Poner(int i, bool presionada)
        {
            if ((abajo[i] != 0) == presionada) return;
            int codigo = presionada ? teclas[i] : abajo[i];
            if (!Mandar(codigo, presionada)) return;
            abajo[i] = presionada ? codigo : 0;
            if (codigo == PosicionPuntoYComa && puntoYComaLocal != 0 && puntoYComaLocal != PosicionPuntoYComa)
                Mandar(puntoYComaLocal, presionada);
        }

        static bool Mandar(int codigo, bool presionada)
        {
            INPUT[] entrada = new INPUT[1];
            entrada[0].Type = 1;
            entrada[0].Key.Scan = (ushort)(codigo & 0xFF);
            entrada[0].Key.Flags = (uint)(0x0008 | ((codigo & 0x100) != 0 ? 0x0001 : 0) | (presionada ? 0 : 0x0002));
            return SendInput(1, entrada, Marshal.SizeOf(typeof(INPUT))) == 1;
        }
    }
}
