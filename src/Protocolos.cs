using System;

namespace UniversalPlasticGuitar
{
    enum Protocolo
    {
        Ps3Gh, Ps3Rb, Ps4Rb, Ps5Rb, Ps3BateriaGh, Ps3BateriaRb, Ps4BateriaRb,
        Ps3Live, Ps4Live, SantrollerLive,
        XboxGh, XboxRb, XboxLive, XboxBateriaGh, XboxBateriaRb
    }

    class Modelo
    {
        public readonly int Vid, Pid, Revision; // revisión 0 = cualquiera
        public readonly Protocolo Protocolo;
        readonly string nombre;
        public string Nombre { get { return L.Ingles ? EnIngles(nombre) : nombre; } }

        static string EnIngles(string s)
        {
            string clase = s.StartsWith("Guitarra ") ? " guitar" : s.StartsWith("Batería ") ? " drums" : null;
            if (clase != null)
            {
                s = s.Substring(s.IndexOf(' ') + 1);
                int p = s.IndexOf(" (", StringComparison.Ordinal);
                s = p > 0 ? s.Insert(p, clase) : s + clase;
            }
            return s.Replace("con receptor", "with receiver").Replace("receptor", "receiver");
        }

        public Modelo(int vid, int pid, Protocolo p, string nombre, int revision = 0)
        {
            Vid = vid; Pid = pid; Protocolo = p; this.nombre = nombre; Revision = revision;
        }
    }

    // Estado de un mando XInput tal como lo entrega Windows
    struct PadX { public ushort Botones; public byte LT, RT; public short LX, LY, RX, RY; }

    // Cómo habla cada instrumento. Los formatos están documentados por la comunidad en PlasticBand:
    // https://github.com/TheNathannator/PlasticBand
    static class Protocolos
    {
        public static readonly Modelo[] Usb =
        {
            // Guitar Hero Live (6 trastes)
            new Modelo(0x12BA, 0x074B, Protocolo.Ps3Live, "Guitar Hero Live (PS3 / Wii U)"),
            new Modelo(0x1430, 0x07BB, Protocolo.Ps4Live, "Guitar Hero Live (PS4)"),
            new Modelo(0x1209, 0x2882, Protocolo.SantrollerLive, "Santroller Live", 0x0700),
            new Modelo(0x1209, 0x2885, Protocolo.SantrollerLive, "Santroller Live (Bluetooth)", 0x0700),
            // 5 trastes
            new Modelo(0x12BA, 0x0100, Protocolo.Ps3Gh, "Guitarra Guitar Hero (PS3)"),
            new Modelo(0x1430, 0x474C, Protocolo.Ps3Gh, "Guitarra World Tour (PC)"),
            new Modelo(0x12BA, 0x0200, Protocolo.Ps3Rb, "Guitarra Rock Band (PS3)"),
            new Modelo(0x1BAD, 0x0004, Protocolo.Ps3Rb, "Guitarra Rock Band (Wii, con receptor)"),
            new Modelo(0x1BAD, 0x3010, Protocolo.Ps3Rb, "Guitarra Rock Band 2/3 (Wii, con receptor)"),
            new Modelo(0x0738, 0x8261, Protocolo.Ps4Rb, "Stratocaster Rock Band 4 (PS4)"),
            new Modelo(0x0E6F, 0x0173, Protocolo.Ps4Rb, "Jaguar Rock Band 4 (PS4)"),
            new Modelo(0x0E6F, 0x024A, Protocolo.Ps4Rb, "Riffmaster (PS4)"),
            new Modelo(0x3651, 0x1500, Protocolo.Ps4Rb, "CRKD SG (PS4)"),
            new Modelo(0x3651, 0x5500, Protocolo.Ps4Rb, "CRKD SG (PS4, receptor)"),
            new Modelo(0x0E6F, 0x0249, Protocolo.Ps5Rb, "Riffmaster (PS5)"),
            new Modelo(0x3651, 0x1600, Protocolo.Ps5Rb, "CRKD SG (PS5)"),
            new Modelo(0x3651, 0x5600, Protocolo.Ps5Rb, "CRKD SG (PS5, receptor)"),
            // baterías
            new Modelo(0x12BA, 0x0120, Protocolo.Ps3BateriaGh, "Batería Guitar Hero (PS3)"),
            new Modelo(0x12BA, 0x0210, Protocolo.Ps3BateriaRb, "Batería Rock Band (PS3)"),
            new Modelo(0x1BAD, 0x0005, Protocolo.Ps3BateriaRb, "Batería Rock Band (Wii, con receptor)"),
            new Modelo(0x1BAD, 0x3110, Protocolo.Ps3BateriaRb, "Batería Rock Band 2/3 (Wii, con receptor)"),
            new Modelo(0x0738, 0x8262, Protocolo.Ps4BateriaRb, "Batería Rock Band 4 MadCatz (PS4)"),
            new Modelo(0x0E6F, 0x0174, Protocolo.Ps4BateriaRb, "Batería Rock Band 4 PDP (PS4)")
        };

        // Instrumentos de Xbox One: Windows no deja leerlos como mando, hace falta otra herramienta
        public static readonly string[] XboxOne =
        {
            "VID_1430&PID_079B", "VID_0738&PID_4161", "VID_0E6F&PID_0170", "VID_0E6F&PID_0248", "VID_3651&PID_4161"
        };

        public static Modelo Buscar(int vid, int pid)
        {
            foreach (Modelo m in Usb) if (m.Vid == vid && m.Pid == pid) return m;
            return null;
        }

        public static Instrumento TipoDe(Protocolo p)
        {
            switch (p)
            {
                case Protocolo.Ps3Live:
                case Protocolo.Ps4Live:
                case Protocolo.SantrollerLive:
                case Protocolo.XboxLive: return Instrumento.GuitarraLive;
                case Protocolo.Ps3BateriaGh:
                case Protocolo.Ps3BateriaRb:
                case Protocolo.Ps4BateriaRb:
                case Protocolo.XboxBateriaGh:
                case Protocolo.XboxBateriaRb: return Instrumento.Bateria;
                default: return Instrumento.Guitarra;
            }
        }

        // mensaje que mantiene vivas las guitarras Live: sin él la barra de rasgueo corta los trastes.
        // Devuelve null si el modelo no lo necesita.
        public static byte[] Latido(Protocolo p)
        {
            if (p == Protocolo.Ps3Live) return new byte[] { 0x00, 0x02, 0x08, 0x20, 0, 0, 0, 0, 0 };
            if (p == Protocolo.Ps4Live) return new byte[] { 0x30, 0x02, 0x08, 0x0A, 0, 0, 0, 0, 0 };
            return null;
        }

        static bool Bit(int valor, int mascara) { return (valor & mascara) != 0; }
        static int Entre(int v, int min, int max) { return Math.Max(min, Math.Min(max, v)); }
        static int Nivel(int v, int maximo) { return Entre(v * 30 / maximo, 0, 30); }        // inclinación 0..30
        static int Porciento(int v, int maximo) { return Entre(v * 100 / maximo, 0, 100); }  // whammy 0..100

        // cruceta como número (0 arriba, 2 derecha, 4 abajo, 6 izquierda; más de 7 = suelta)
        static void Cruceta(Estado e, int valor, bool rasgueaConElla)
        {
            int h = valor & 0x0F;
            if (h > 7) h = -1;
            if (rasgueaConElla)
            {
                e.Arriba = h == 0 || h == 1 || h == 7;
                e.Abajo = h >= 3 && h <= 5;
            }
            e.StickX = h == 6 ? 4 : h == 2 ? 60 : 32;
        }

        static void Trastes(Estado e, bool a, bool b, bool c, bool d, bool f)
        {
            e.Verde = a; e.Rojo = b; e.Amarillo = c; e.Azul = d; e.Naranja = f;
        }

        // Lee un informe HID. Devuelve la inclinación (0..30), -1 si no se entiende
        // o -2 si el receptor avisa que no hay guitarra.
        public static int Leer(Protocolo p, byte[] r, Estado e)
        {
            switch (p)
            {
                case Protocolo.Ps3Gh:
                    if (r.Length < 22) return -1;
                    Trastes(e, Bit(r[1], 0x02), Bit(r[1], 0x04), Bit(r[1], 0x01), Bit(r[1], 0x08), Bit(r[1], 0x10));
                    e.Menos = Bit(r[2], 0x01); e.Mas = Bit(r[2], 0x02);
                    Cruceta(e, r[3], true);
                    e.Whammy = Porciento(r[6] - 0x80, 127);
                    return Nivel(0x200 - (r[20] | r[21] << 8), 110);

                case Protocolo.Ps3Rb:
                    if (r.Length < 8) return -1;
                    Trastes(e, Bit(r[1], 0x02), Bit(r[1], 0x04), Bit(r[1], 0x08), Bit(r[1], 0x01), Bit(r[1], 0x10));
                    e.Menos = Bit(r[2], 0x01); e.Mas = Bit(r[2], 0x02);
                    Cruceta(e, r[3], true);
                    e.Whammy = r[6] >= 0x7E && r[6] <= 0x81 ? 0 : Porciento(r[6], 255); // vuelve al centro si no se toca
                    return Bit(r[1], 0x20) ? 30 : 0;

                case Protocolo.Ps4Rb:
                {
                    if (r.Length < 48 || r[0] != 0x01) return -1;
                    int t = r[46] | r[47]; // trastes de arriba o de solo
                    Trastes(e, Bit(t, 1), Bit(t, 2), Bit(t, 4), Bit(t, 8), Bit(t, 16));
                    e.Menos = Bit(r[6], 0x10); e.Mas = Bit(r[6], 0x20);
                    Cruceta(e, r[5], true);
                    e.Whammy = Porciento(r[44], 255);
                    return Nivel(r[45], 255);
                }

                case Protocolo.Ps5Rb:
                {
                    if (r.Length < 45 || r[0] != 0x01) return -1;
                    int t = r[43] | r[44];
                    Trastes(e, Bit(t, 1), Bit(t, 2), Bit(t, 4), Bit(t, 8), Bit(t, 16));
                    e.Menos = Bit(r[9], 0x10); e.Mas = Bit(r[9], 0x20);
                    Cruceta(e, r[8], true);
                    e.Whammy = Porciento(r[41], 255);
                    return Nivel(r[42], 255);
                }

                case Protocolo.Ps3BateriaGh:
                    if (r.Length < 8) return -1;
                    Trastes(e, Bit(r[1], 0x02), Bit(r[1], 0x04), Bit(r[1], 0x08), Bit(r[1], 0x01), Bit(r[1], 0x20));
                    e.Pedal = Bit(r[1], 0x10);
                    e.Menos = Bit(r[2], 0x01); e.Mas = Bit(r[2], 0x02);
                    Cruceta(e, r[3], true);
                    return 0;

                case Protocolo.Ps3BateriaRb:
                    if (r.Length < 8) return -1;
                    Trastes(e, Bit(r[1], 0x02), Bit(r[1], 0x04), Bit(r[1], 0x08), Bit(r[1], 0x01), false);
                    e.Pedal = Bit(r[1], 0x30);
                    e.Menos = Bit(r[2], 0x01); e.Mas = Bit(r[2], 0x02);
                    if (Bit(r[2], 0x08)) { e.Arriba = e.Abajo = false; } // los platillos mueven la cruceta
                    else Cruceta(e, r[3], true);
                    return 0;

                case Protocolo.Ps4BateriaRb:
                    if (r.Length < 50 || r[0] != 0x01) return -1;
                    // parche o platillo de cada color, por la fuerza del golpe
                    Trastes(e, r[46] > 0 || r[49] > 0, r[43] > 0, r[45] > 0 || r[47] > 0, r[44] > 0 || r[48] > 0, false);
                    e.Pedal = Bit(r[6], 0x03);
                    e.Menos = Bit(r[6], 0x10); e.Mas = Bit(r[6], 0x20);
                    Cruceta(e, r[5], true);
                    return 0;

                case Protocolo.Ps3Live:
                    if (r.Length < 22) return -1;
                    Trastes(e, Bit(r[1], 0x02), Bit(r[1], 0x04), Bit(r[1], 0x08), Bit(r[1], 0x01), Bit(r[1], 0x10));
                    e.Pedal = Bit(r[1], 0x20);
                    e.Menos = Bit(r[2], 0x01); e.Mas = Bit(r[2], 0x02);
                    Cruceta(e, r[3], false);
                    e.Arriba = r[5] < 0x40; e.Abajo = r[5] > 0xC0;
                    e.Whammy = Porciento(r[7] - 0x80, 127);
                    return Nivel(r[20] - 0x80, 127);

                case Protocolo.Ps4Live:
                    if (r.Length < 26 || r[0] != 0x01) return -1;
                    if (r[25] == 0) return -2;
                    Trastes(e, Bit(r[5], 0x20), Bit(r[5], 0x40), Bit(r[5], 0x80), Bit(r[5], 0x10), Bit(r[6], 0x01));
                    e.Pedal = Bit(r[6], 0x02);
                    e.Mas = Bit(r[6], 0x20); e.Menos = Bit(r[6], 0x80);
                    Cruceta(e, r[5], false);
                    e.Arriba = r[2] < 0x40; e.Abajo = r[2] > 0xC0;
                    e.Whammy = Porciento(r[4] - 0x80, 127);
                    return Nivel(r[3] - 0x80, 127);

                case Protocolo.SantrollerLive:
                    if (r.Length < 6 || r[0] != 0x01) return -1;
                    Trastes(e, Bit(r[1], 0x01), Bit(r[1], 0x02), Bit(r[1], 0x04), Bit(r[1], 0x08), Bit(r[1], 0x10));
                    e.Pedal = Bit(r[1], 0x20);
                    e.Menos = Bit(r[1], 0x40); e.Mas = Bit(r[1], 0x80);
                    Cruceta(e, r[3], true);
                    e.Whammy = Porciento(r[4], 255);
                    return Nivel(r[5] - 0x80, 127);
            }
            return -1;
        }

        const int Arriba = 0x0001, Abajo = 0x0002, Izq = 0x0004, Der = 0x0008, Start = 0x0010, Back = 0x0020,
                  ClicIzq = 0x0040, LB = 0x0100, RB = 0x0200, A = 0x1000, B = 0x2000, X = 0x4000, Y = 0x8000;

        // Instrumentos de Xbox 360. Devuelve la inclinación (0..30).
        public static int Leer(Protocolo p, PadX m, Estado e)
        {
            int b = m.Botones;
            e.Mas = Bit(b, Start); e.Menos = Bit(b, Back);
            e.Arriba = Bit(b, Arriba); e.Abajo = Bit(b, Abajo);
            e.StickX = Bit(b, Izq) ? 4 : Bit(b, Der) ? 60 : 32;
            switch (p)
            {
                case Protocolo.XboxGh:
                case Protocolo.XboxRb:
                    Trastes(e, Bit(b, A), Bit(b, B), Bit(b, Y), Bit(b, X), Bit(b, LB));
                    e.Whammy = Porciento(m.RX + 32768, 65535);
                    return Nivel(m.RY, 32767);

                case Protocolo.XboxLive: // en esta guitarra el whammy y la inclinación van cambiados de eje
                    Trastes(e, Bit(b, A), Bit(b, B), Bit(b, Y), Bit(b, X), Bit(b, LB));
                    e.Pedal = Bit(b, RB);
                    e.Arriba = Bit(b, Arriba) || m.LY > 16000;
                    e.Abajo = Bit(b, Abajo) || m.LY < -16000;
                    e.Whammy = Porciento(m.RY, 32767);
                    return Nivel(m.RX, 32767);

                case Protocolo.XboxBateriaGh:
                    Trastes(e, Bit(b, A), Bit(b, B), Bit(b, Y), Bit(b, X), Bit(b, RB));
                    e.Pedal = Bit(b, LB);
                    return 0;

                case Protocolo.XboxBateriaRb:
                    Trastes(e, Bit(b, A), Bit(b, B), Bit(b, Y), Bit(b, X), false);
                    e.Pedal = Bit(b, LB | ClicIzq);
                    return 0;
            }
            return 0;
        }
    }
}
