using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace UniversalPlasticGuitar
{
    // Instrumento de Xbox 360 (cable o receptor inalámbrico). Windows ya lo entiende.
    class DispositivoXInput : Dispositivo
    {
        [StructLayout(LayoutKind.Sequential)]
        struct ESTADO { public uint Paquete; public PadX Pad; }
        [StructLayout(LayoutKind.Sequential)]
        struct CAPACIDADES { public byte Tipo, Subtipo; public ushort Banderas; public PadX Pad; public ushort MotorIzq, MotorDer; }

        [DllImport("xinput1_4.dll")]
        static extern uint XInputGetState(uint i, out ESTADO s);
        [DllImport("xinput1_4.dll")]
        static extern uint XInputGetCapabilities(uint i, uint banderas, out CAPACIDADES c);
        [DllImport("winmm.dll")]
        static extern uint timeBeginPeriod(uint ms);
        [DllImport("winmm.dll")]
        static extern uint timeEndPeriod(uint ms);

        readonly uint puesto;
        readonly Protocolo protocolo;

        public DispositivoXInput(Gestor gestor, string ruta, int puesto, Protocolo protocolo) : base(gestor, ruta)
        {
            this.puesto = (uint)puesto;
            this.protocolo = protocolo;
            E.Origen = "Xbox";
        }

        // lo que Windows dice de cada puesto, para los reportes (subtipo 1 = mando normal o virtual)
        public static System.Collections.Generic.List<string> Presentes()
        {
            System.Collections.Generic.List<string> res = new System.Collections.Generic.List<string>();
            for (uint i = 0; i < 4; i++)
            {
                CAPACIDADES c;
                if (XInputGetCapabilities(i, 0, out c) == 0)
                    res.Add("XInput " + i + ": subtype " + c.Subtipo + ", flags " + c.Banderas.ToString("X4"));
            }
            return res;
        }

        public override string Detalle { get { return Nombre(protocolo); } }

        // Qué instrumento hay en un puesto XInput, o null si es un mando normal o no hay nada.
        // Los mandos virtuales de la app se anuncian como mando normal, así que nunca se leen a sí mismos.
        public static Protocolo? Identificar(int puesto)
        {
            CAPACIDADES c;
            if (XInputGetCapabilities((uint)puesto, 0, out c) != 0) return null;
            return Clasificar(c.Subtipo, c.Banderas, c.Pad.LX == 0 && c.Pad.LY == 0 && c.Pad.RX == 0 && c.Pad.RY == 0, puesto);
        }

        public static Protocolo? Clasificar(byte subtipo, ushort banderas, bool sinEjes, int puesto)
        {
            switch (subtipo)
            {
                case 6:  // guitarra
                case 11: return Protocolo.XboxRb;
                case 7:  // guitarra alterna: la de 6 trastes además dice "sin navegación"
                    return (banderas & 0x0010) != 0 ? Protocolo.XboxLive : Protocolo.XboxGh;
                case 8:  // batería: las de Rock Band tienen vibración o no declaran ejes
                    return (banderas & 0x0001) != 0 || sinEjes ? Protocolo.XboxBateriaRb : Protocolo.XboxBateriaGh;
                default: return null;
            }
        }

        static string Nombre(Protocolo p)
        {
            return p == Protocolo.XboxLive ? "Guitar Hero Live (Xbox 360)"
                 : p == Protocolo.XboxGh ? L.T("Guitarra Guitar Hero (Xbox 360)", "Guitar Hero guitar (Xbox 360)")
                 : p == Protocolo.XboxRb ? L.T("Guitarra Rock Band (Xbox 360)", "Rock Band guitar (Xbox 360)")
                 : p == Protocolo.XboxBateriaGh ? L.T("Batería Guitar Hero (Xbox 360)", "Guitar Hero drums (Xbox 360)")
                 : L.T("Batería Rock Band (Xbox 360)", "Rock Band drums (Xbox 360)");
        }

        protected override void Atender()
        {
            ESTADO s;
            if (XInputGetState(puesto, out s) != 0) return;
            if (!gestor.Ocupar(this)) return;
            E.Conectado = true;
            E.Tipo = Protocolos.TipoDe(protocolo);
            Log(L.T(Nombre(protocolo) + " detectada.", Nombre(protocolo) + " detected.")
                + (SeConvierte ? "" : L.T(" El juego la lee directo.", " The game reads it directly.")));

            timeBeginPeriod(1);
            try
            {
                while (!salir)
                {
                    if (XInputGetState(puesto, out s) != 0) return;
                    int nivel = Protocolos.Leer(protocolo, s.Pad, E);
                    if (E.Tipo == Instrumento.Bateria)
                    {
                        bool[] ahora = { E.Verde, E.Rojo, E.Amarillo, E.Azul, E.Naranja, E.Pedal };
                        for (int i = 0; i < ahora.Length; i++) if (ahora[i]) E.Golpe(i);
                    }
                    else { Inclinar(nivel); Angular(nivel * 2.0); }
                    Enviar();
                    Thread.Sleep(SeConvierte ? 2 : 12);
                }
            }
            finally { timeEndPeriod(1); }
        }
    }
}
