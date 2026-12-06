using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace UniversalPlasticGuitar
{
    // Animaciones paso a paso de cómo conectar cada tipo de instrumento. Se usan en el asistente
    // "Agregar" y para generar el GIF y el video de la documentación. Lienzo propio de 360 x 270.
    static class Guia
    {
        public const float Ancho = 360, Alto = 270, Duracion = 12f;
        public const int Wii = 0, PlayStation = 1, Xbox360 = 2, XboxOne = 3, Tipos = 4;

        static readonly float[] cortes = { 0, 3.2f, 5.8f, 9.4f, Duracion };

        static readonly Color Blanco = Color.FromArgb(240, 240, 244);
        static readonly Color Borde = Color.FromArgb(160, 162, 172);
        static readonly Color Oscuro = Color.FromArgb(18, 16, 19);
        static readonly Color Caja = Color.FromArgb(70, 72, 80);
        static readonly Color Led = Color.FromArgb(70, 150, 255);
        static readonly Color Verde = Color.FromArgb(82, 200, 74);

        // ============================== Textos ==============================
        public static string Nombre(int tipo)
        {
            return tipo == Wii ? "Wii" : tipo == PlayStation ? "PlayStation" : tipo == Xbox360 ? "Xbox 360" : "Xbox One";
        }

        public static string Como(int tipo)
        {
            return tipo == Wii ? L.T("Por Bluetooth, con el control de Wii", "Bluetooth, through the Wii Remote")
                 : tipo == PlayStation ? L.T("Receptor o cable USB", "USB receiver or cable")
                 : tipo == Xbox360 ? L.T("Receptor inalámbrico o cable", "Wireless receiver or cable")
                 : L.T("Adaptador inalámbrico de Xbox", "Xbox wireless adapter");
        }

        public static string Ejemplos(int tipo)
        {
            return tipo == Wii ? L.T("Guitarra y batería de Wii", "Wii guitar and drums")
                 : tipo == PlayStation ? L.T("PS3, PS4, PS5 y receptores de Wii U / Live", "PS3, PS4, PS5 and Wii U / Live dongles")
                 : tipo == Xbox360 ? "Guitar Hero, Rock Band, Live"
                 : L.T("Guitar Hero Live y Rock Band 4", "Guitar Hero Live and Rock Band 4");
        }

        public static string[] Pasos(int tipo)
        {
            if (tipo == Wii) return new string[]
            {
                L.T("Conecta la guitarra o la batería al control.", "Plug the guitar or drums into the Wii Remote."),
                L.T("Pulsa «Enlazar» aquí abajo.", "Press “Pair” below."),
                L.T("Quita la tapa de las pilas y presiona el botón rojo.", "Open the battery cover and press the red button."),
                L.T("Cuando la luz se quede fija, ya está.", "When the light stays on, you are done.")
            };
            if (tipo == PlayStation) return new string[]
            {
                L.T("Conecta el receptor USB (o el cable) a la PC.", "Plug the USB receiver (or cable) into the PC."),
                L.T("Prende la guitarra con el botón PS.", "Turn the guitar on with the PS button."),
                L.T("Espera a que la luz quede fija.", "Wait until the light stays on."),
                L.T("Aparece sola en la app: no hay que instalar nada.", "It shows up by itself: nothing to install.")
            };
            if (tipo == Xbox360) return new string[]
            {
                L.T("Conecta el receptor inalámbrico (o el cable).", "Plug in the wireless receiver (or cable)."),
                L.T("Presiona sincronizar en el receptor y en la guitarra.", "Press sync on the receiver and on the guitar."),
                L.T("Prende con el botón guía; la luz queda fija.", "Turn it on with the guide button; the light stays on."),
                L.T("Aparece sola en la app: no hay que instalar nada.", "It shows up by itself: nothing to install.")
            };
            return new string[]
            {
                L.T("Instala RB4InstrumentMapper y ViGEmBus.", "Install RB4InstrumentMapper and ViGEmBus."),
                L.T("Conecta el adaptador inalámbrico de Xbox.", "Plug in the Xbox wireless adapter."),
                L.T("Sincroniza: botón del adaptador y de la guitarra.", "Sync: the adapter button and the guitar button."),
                L.T("En RB4InstrumentMapper pulsa Start y a jugar.", "In RB4InstrumentMapper press Start and play.")
            };
        }

        static string[] Rotulos(int tipo)
        {
            if (tipo == Wii) return new string[]
            {
                L.T("Conecta el instrumento al control", "Plug it into the Wii Remote"),
                L.T("Pulsa Enlazar en la app", "Press Pair in the app"),
                L.T("Presiona el botón rojo", "Press the red button"),
                L.T("¡Listo! La luz se queda fija", "Done! The light stays on")
            };
            if (tipo == PlayStation) return new string[]
            {
                L.T("Conecta el receptor USB", "Plug in the USB receiver"),
                L.T("Presiona el botón PS", "Press the PS button"),
                L.T("Espera la luz fija", "Wait for a solid light"),
                L.T("¡Listo! Ya aparece sola", "Done! It shows up by itself")
            };
            if (tipo == Xbox360) return new string[]
            {
                L.T("Conecta el receptor", "Plug in the receiver"),
                L.T("Sincroniza receptor y guitarra", "Sync receiver and guitar"),
                L.T("Prende con el botón guía", "Turn on with the guide button"),
                L.T("¡Listo! Ya aparece sola", "Done! It shows up by itself")
            };
            return new string[]
            {
                L.T("Instala RB4InstrumentMapper", "Install RB4InstrumentMapper"),
                L.T("Conecta el adaptador de Xbox", "Plug in the Xbox adapter"),
                L.T("Sincroniza los dos", "Sync them both"),
                L.T("Pulsa Start en ese programa", "Press Start in that program")
            };
        }

        public static int Paso(float tiempo)
        {
            float t = tiempo % Duracion;
            return t < cortes[1] ? 0 : t < cortes[2] ? 1 : t < cortes[3] ? 2 : 3;
        }

        // segundo en el que empieza un paso, para saltar a él
        public static float Inicio(int paso) { return cortes[paso]; }

        // avance de 0 a 1 entre dos momentos, con frenado al final
        static float Tramo(float t, float desde, float hasta)
        {
            return Animador.Suave((t - desde) / (hasta - desde));
        }

        static int Alfa(float v) { return Math.Max(0, Math.Min(255, (int)v)); }

        // =========================== Escena completa ===========================
        // tiempo en segundos; se repite solo
        public static void Dibujar(Graphics g, RectangleF area, float tiempo, int tipo)
        {
            float t = tiempo % Duracion;
            int paso = Paso(t);
            float local = t - cortes[paso];

            GraphicsState antes = g.Save();
            float escala = Math.Min(area.Width / Ancho, area.Height / Alto);
            g.TranslateTransform(area.X + (area.Width - Ancho * escala) / 2, area.Y + (area.Height - Alto * escala) / 2);
            g.ScaleTransform(escala, escala);
            Tema.Redonda(g, new RectangleF(0, 0, Ancho, Alto), 10, Tema.Fondo);
            using (GraphicsPath recorte = Tema.Redondo(new RectangleF(0, 0, Ancho, Alto), 10)) g.SetClip(recorte, CombineMode.Intersect);

            GraphicsState escena = g.Save();
            g.TranslateTransform(260 * (1 - Tramo(local, 0, 0.35f)), 0); // cada paso entra desde la derecha
            if (tipo == Wii)
            {
                if (paso == 0) WiiConectar(g, local);
                else if (paso == 1) WiiPulsar(g, local);
                else if (paso == 2) WiiBotonRojo(g, local);
                else WiiListo(g, local);
            }
            else if (tipo == PlayStation)
            {
                if (paso == 0) EnchufarReceptor(g, local, PlayStation);
                else if (paso == 1) BotonPS(g, local);
                else if (paso == 2) LuzFija(g, local);
                else Listo(g, local);
            }
            else if (tipo == Xbox360)
            {
                if (paso == 0) EnchufarReceptor(g, local, Xbox360);
                else if (paso == 1) Sincronizar(g, local, Xbox360);
                else if (paso == 2) BotonGuia(g, local);
                else Listo(g, local);
            }
            else
            {
                if (paso == 0) Instalar(g, local);
                else if (paso == 1) EnchufarReceptor(g, local, XboxOne);
                else if (paso == 2) Sincronizar(g, local, XboxOne);
                else PulsarStart(g, local);
            }
            g.Restore(escena);

            // rótulo del paso
            bool fin = paso == 3;
            Tema.Redonda(g, new RectangleF(12, 12, 30, 28), 7, fin ? Tema.Bien : Tema.Marca);
            Tema.Titulo(g, fin ? "ok" : (paso + 1).ToString(), 15, fin ? Oscuro : Color.White,
                        new RectangleF(12, 12, 30, 27), StringAlignment.Center);
            Tema.Titulo(g, Rotulos(tipo)[paso], 15, Color.White, new RectangleF(50, 12, 306, 28), StringAlignment.Near);

            // avance por pasos
            for (int i = 0; i < 4; i++)
            {
                RectangleF r = new RectangleF(14 + i * 84, Alto - 12, 78, 5);
                Tema.Redonda(g, r, 3, Tema.Control);
                float lleno = Math.Max(0, Math.Min(1, (t - cortes[i]) / (cortes[i + 1] - cortes[i])));
                if (lleno > 0.04f) Tema.Redonda(g, new RectangleF(r.X, r.Y, r.Width * lleno, r.Height), 3, i == 3 ? Tema.Bien : Tema.Marca);
            }
            g.Restore(antes);
        }

        // arcos que viajan: señal inalámbrica
        static void Ondas(Graphics g, float x, float y, float t, Color c)
        {
            for (int k = 0; k < 3; k++)
            {
                float p = (t * 0.8f + k / 3f) % 1;
                float r = 8 + 26 * p;
                using (Pen pen = new Pen(Color.FromArgb(Alfa(230 * (1 - p)), c), 2.5f))
                {
                    pen.StartCap = pen.EndCap = LineCap.Round;
                    g.DrawArc(pen, x - r, y - r, r * 2, r * 2, -38, 76);
                }
            }
        }

        // ============================= Piezas comunes ===========================
        // la guitarra en pequeño, con el mástil hacia arriba; (x, y) es su centro
        static void Guitarrita(Graphics g, float x, float y, float escala, float balanceo)
        {
            GraphicsState antes = g.Save();
            g.TranslateTransform(x, y);
            g.RotateTransform(-68 + balanceo);
            g.ScaleTransform(escala, escala);
            g.TranslateTransform(-810, -275);
            Dibujo.Silueta(g);
            g.Restore(antes);
        }

        static void Cable(Graphics g, PointF a, PointF b, PointF c, PointF d)
        {
            using (Pen p = new Pen(Color.FromArgb(92, 88, 100), 7))
            {
                p.StartCap = p.EndCap = LineCap.Round;
                g.DrawBezier(p, a, b, c, d);
            }
        }

        static void Monitor(Graphics g, float x, float y, float w, float h)
        {
            Tema.Redonda(g, new RectangleF(x, y, w, h), 8, Caja);
            Tema.Redonda(g, new RectangleF(x + 6, y + 6, w - 12, h - 12), 4, Tema.Panel);
            using (SolidBrush b = new SolidBrush(Caja))
            {
                g.FillRectangle(b, x + w / 2 - 10, y + h, 20, 12);
                g.FillRectangle(b, x + w / 2 - 30, y + h + 10, 60, 6);
            }
        }

        // el costado de la PC con su puerto USB
        static void Torre(Graphics g, float x, float y)
        {
            Tema.Redonda(g, new RectangleF(x, y, 96, 164), 10, Caja);
            Tema.Redonda(g, new RectangleF(x + 8, y + 8, 80, 148), 6, Color.FromArgb(40, 44, 50));
            Tema.Redonda(g, new RectangleF(x - 4, y + 64, 18, 34), 3, Oscuro);
            Tema.Titulo(g, "USB", 11, Tema.Gris, new RectangleF(x + 18, y + 70, 50, 20), StringAlignment.Near);
            Tema.Circulo(g, x + 48, y + 28, 7, Tema.Bien);
            for (int i = 0; i < 4; i++) Tema.Redonda(g, new RectangleF(x + 22, y + 112 + i * 9, 52, 3), 1.5f, Caja);
        }

        // receptores USB. (x, y) es la esquina; la clavija sale por la derecha
        static void Receptor(Graphics g, float x, float y, int tipo, bool encendido)
        {
            Color luz = tipo == Xbox360 ? Verde : tipo == XboxOne ? Color.White : Led;
            Tema.Redonda(g, new RectangleF(x + 62, y + 9, 26, 24), 2, Borde);
            using (SolidBrush b = new SolidBrush(Oscuro))
            {
                g.FillRectangle(b, x + 70, y + 14, 12, 4);
                g.FillRectangle(b, x + 70, y + 24, 12, 4);
            }
            Color cuerpo = tipo == Xbox360 ? Color.FromArgb(222, 223, 228) : tipo == XboxOne ? Color.FromArgb(30, 30, 34) : Color.FromArgb(48, 52, 60);
            Tema.Redonda(g, new RectangleF(x + 3, y + 4, 66, 42), 12, Color.FromArgb(110, 0, 0, 0));
            Tema.Redonda(g, new RectangleF(x, y, 66, 42), 12, cuerpo);
            Tema.Contorno(g, new RectangleF(x, y, 66, 42), 12, Borde, 1.5f);
            if (encendido) Tema.Circulo(g, x + 22, y + 21, 12, Color.FromArgb(80, luz));
            Tema.Circulo(g, x + 22, y + 21, 5.5f, encendido ? luz : Caja);
            Tema.Circulo(g, x + 47, y + 21, 7, tipo == Xbox360 ? Caja : Borde);
        }

        static void BotonLetras(Graphics g, float x, float y, float radio, string letras, bool pulsado, float t)
        {
            if (pulsado)
                for (int k = 0; k < 2; k++)
                {
                    float p = (t * 1.2f + k * 0.5f) % 1;
                    Tema.Aro(g, x, y, radio + radio * 1.3f * p, Color.FromArgb(Alfa(220 * (1 - p)), Led), 2.5f);
                }
            float r = pulsado ? radio * 0.9f : radio;
            Tema.Circulo(g, x + 1, y + 3, r + 2, Color.FromArgb(110, 0, 0, 0));
            Tema.Circulo(g, x, y, r, pulsado ? Led : Color.FromArgb(58, 62, 72));
            Tema.Aro(g, x, y, r, Borde, 2);
            Tema.Titulo(g, letras, radio * 0.85f, Color.White, new RectangleF(x - radio * 2, y - radio, radio * 4, radio * 2), StringAlignment.Center);
        }

        // botón guía con su anillo de cuatro luces. cual: 0..3 una luz, -1 todas, -2 ninguna
        static void Anillo(Graphics g, float x, float y, float radio, int cual)
        {
            Tema.Circulo(g, x + 2, y + 4, radio + 3, Color.FromArgb(110, 0, 0, 0));
            Tema.Circulo(g, x, y, radio, Color.FromArgb(52, 54, 60));
            for (int i = 0; i < 4; i++)
            {
                bool si = cual == -1 || cual == i;
                int[] angulos = { 180, 270, 90, 0 }; // arriba izquierda, arriba derecha, abajo izquierda, abajo derecha
                float a = angulos[i];
                RectangleF r = new RectangleF(x - radio * 0.8f, y - radio * 0.8f, radio * 1.6f, radio * 1.6f);
                if (si) using (Pen p = new Pen(Color.FromArgb(70, Verde), radio * 0.34f)) g.DrawArc(p, r, a + 8, 74);
                using (Pen p = new Pen(si ? Verde : Caja, radio * 0.16f)) g.DrawArc(p, r, a + 8, 74);
            }
            Tema.Circulo(g, x, y, radio * 0.56f, Color.FromArgb(214, 216, 222));
            using (Pen p = new Pen(Caja, radio * 0.11f))
            {
                p.StartCap = p.EndCap = LineCap.Round;
                float d = radio * 0.22f;
                g.DrawArc(p, x - d * 2.2f, y - d * 1.5f, d * 3, d * 3, -50, 100);
                g.DrawArc(p, x - d * 0.8f, y - d * 1.5f, d * 3, d * 3, 130, 100);
            }
        }

        static void Cursor_(Graphics g, float cx, float cy)
        {
            PointF[] cursor =
            {
                new PointF(cx, cy), new PointF(cx, cy + 27), new PointF(cx + 7, cy + 21), new PointF(cx + 12, cy + 31),
                new PointF(cx + 18, cy + 28), new PointF(cx + 13, cy + 18), new PointF(cx + 21, cy + 18)
            };
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillPolygon(b, cursor);
            using (Pen p = new Pen(Oscuro, 2)) g.DrawPolygon(p, cursor);
        }

        static void Palomita(Graphics g, float x, float y, float radio, float v)
        {
            if (v <= 0) return;
            Tema.Circulo(g, x, y, radio * v, Tema.Bien);
            if (v < 0.6f) return;
            using (Pen p = new Pen(Oscuro, radio * 0.25f))
            {
                p.StartCap = p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;
                g.DrawLines(p, new PointF[]
                {
                    new PointF(x - radio * 0.46f, y), new PointF(x - radio * 0.12f, y + radio * 0.38f), new PointF(x + radio * 0.54f, y - radio * 0.37f)
                });
            }
        }

        static void Chispa(Graphics g, float x, float y, float p, Color c)
        {
            if (p < 0 || p > 1) return;
            float s = Animador.Suave(p), queda = 1 - p;
            using (Pen pen = new Pen(Color.FromArgb(Alfa(255 * queda), c), 1 + 3 * queda))
            {
                pen.StartCap = pen.EndCap = LineCap.Round;
                for (int k = 0; k < 8; k++)
                {
                    double a = Math.PI * k / 4 + 0.3;
                    float d = 14 + 32 * s, h = d + 12 * queda;
                    g.DrawLine(pen, x + (float)Math.Cos(a) * d, y + (float)Math.Sin(a) * d, x + (float)Math.Cos(a) * h, y + (float)Math.Sin(a) * h);
                }
            }
        }

        // flecha roja que apunta en la dirección dada (grados)
        static void Flecha(Graphics g, float x, float y, float grados)
        {
            GraphicsState antes = g.Save();
            g.TranslateTransform(x, y);
            g.RotateTransform(grados);
            using (SolidBrush b = new SolidBrush(Tema.Marca))
                g.FillPolygon(b, new PointF[]
                {
                    new PointF(22, 0), new PointF(4, -15), new PointF(4, -6), new PointF(-20, -6),
                    new PointF(-20, 6), new PointF(4, 6), new PointF(4, 15)
                });
            g.Restore(antes);
        }

        // =========================== USB y Xbox ===========================
        static void EnchufarReceptor(Graphics g, float t, int tipo)
        {
            float entra = Tramo(t, 0.6f, 1.8f);
            float x = 70 + 106 * entra;
            Torre(g, 260, 62);
            Receptor(g, x, 122, tipo, t > 2.0f && (int)(t * 4) % 2 == 0);
            if (t < 1.6f) Flecha(g, 40 + 10 * (float)Math.Abs(Math.Sin(t * 5)), 144, 0);
            if (t > 1.8f) Chispa(g, 258, 143, (t - 1.8f) / 0.8f, Tema.Cian);
            Tema.Escribir(g, tipo == PlayStation ? L.T("el de tu guitarra", "the one for your guitar")
                           : tipo == Xbox360 ? L.T("o el cable USB", "or the USB cable") : L.T("o cable no: va sin él", "wireless only"),
                          13, false, Tema.Tenue, new RectangleF(20, 200, 220, 22), StringAlignment.Center);
        }

        static void BotonPS(Graphics g, float t)
        {
            Guitarrita(g, 86, 150, 0.128f, 0);
            Tema.Redonda(g, new RectangleF(176, 72, 156, 148), 16, Color.FromArgb(34, 36, 42));
            Tema.Contorno(g, new RectangleF(176, 72, 156, 148), 16, Caja, 2);
            bool pulsando = t > 1.1f && (t - 1.1f) % 1.0f < 0.4f;
            BotonLetras(g, 254, 128, 30, "PS", pulsando, t);
            Tema.Escribir(g, L.T("en la guitarra", "on the guitar"), 12, false, Tema.Tenue, new RectangleF(176, 188, 156, 20), StringAlignment.Center);
            if (t > 0.5f) Flecha(g, 254 + (pulsando ? 38 : 48), 128, 180);
        }

        static void LuzFija(Graphics g, float t)
        {
            Torre(g, 260, 62);
            bool fija = t > 2.0f;
            Receptor(g, 176, 122, PlayStation, fija || (int)(t * 5) % 2 == 0);
            Guitarrita(g, 66, 150, 0.122f, (float)Math.Sin(t * 3) * 3);
            Ondas(g, 112, 143, t, Led);
            if (fija) Chispa(g, 198, 143, (t - 2.0f) / 0.9f, Led);
            Tema.Titulo(g, fija ? L.T("fija", "solid") : L.T("parpadeando...", "blinking..."), 14, fija ? Tema.Bien : Tema.Gris,
                        new RectangleF(140, 176, 120, 22), StringAlignment.Center);
        }

        static void Sincronizar(Graphics g, float t, int tipo)
        {
            // el receptor y la guitarra, cada uno con su botón de sincronizar
            Tema.Redonda(g, new RectangleF(34, 76, 128, 140), 16, Color.FromArgb(34, 36, 42));
            Tema.Redonda(g, new RectangleF(198, 76, 128, 140), 16, Color.FromArgb(34, 36, 42));
            Receptor(g, 52, 92, tipo, (int)(t * 5) % 2 == 0);
            Guitarrita(g, 262, 124, 0.062f, 0);
            bool uno = t > 0.5f, dos = t > 1.2f;
            BotonLetras(g, 98, 190, 17, "", uno && (t % 0.9f) < 0.5f, t);
            BotonLetras(g, 262, 190, 17, "", dos && (t % 0.9f) < 0.5f, t + 0.3f);
            Tema.Titulo(g, "1", 14, Color.White, new RectangleF(78, 180, 40, 20), StringAlignment.Center);
            Tema.Titulo(g, "2", 14, Color.White, new RectangleF(242, 180, 40, 20), StringAlignment.Center);
            Tema.Escribir(g, tipo == Xbox360 ? L.T("receptor", "receiver") : L.T("adaptador", "adapter"), 12, false, Tema.Tenue,
                          new RectangleF(34, 220, 128, 20), StringAlignment.Center);
            Tema.Escribir(g, L.T("guitarra", "guitar"), 12, false, Tema.Tenue, new RectangleF(198, 220, 128, 20), StringAlignment.Center);
            if (t > 1.6f) Ondas(g, 164, 146, t, tipo == Xbox360 ? Verde : Blanco);
        }

        static void BotonGuia(Graphics g, float t)
        {
            Guitarrita(g, 86, 150, 0.128f, 0);
            bool fija = t > 2.2f;
            Anillo(g, 250, 138, 62, t < 0.8f ? -2 : fija ? 0 : (int)(t * 9) % 4);
            if (t < 1.4f) Flecha(g, 250, 52 + 8 * (float)Math.Abs(Math.Sin(t * 6)), 90);
            if (fija) Chispa(g, 216, 106, (t - 2.2f) / 0.9f, Verde);
            Tema.Titulo(g, fija ? L.T("jugador 1", "player 1") : L.T("buscando...", "searching..."), 14, fija ? Tema.Bien : Tema.Gris,
                        new RectangleF(190, 214, 120, 22), StringAlignment.Center);
        }

        static void Listo(Graphics g, float t)
        {
            Guitarrita(g, 74, 148, 0.122f, (float)Math.Sin(t * 4) * 4);
            Monitor(g, 214, 90, 116, 82);
            for (int k = 0; k < 5; k++) // señal que viaja
            {
                float p = (t * 0.8f + k / 5f) % 1;
                Tema.Circulo(g, 116 + 92 * p, 132 - 22 * (float)Math.Sin(p * Math.PI), 4,
                             Color.FromArgb(Alfa(255 * (float)Math.Sin(p * Math.PI)), Tema.Cian));
            }
            Palomita(g, 272, 131, 26, Tramo(t, 0.35f, 0.8f));
            if (t > 0.35f && t < 1.6f) Chispa(g, 272, 131, (t - 0.35f) / 1.25f, Tema.Bien);
            Tema.Titulo(g, L.T("Conectado", "Connected"), 20, Tema.Bien, new RectangleF(0, 212, Ancho, 28), StringAlignment.Center);
        }

        // ventana del programa que hace falta para Xbox One
        static void Programa_(Graphics g, string boton, bool pulsado)
        {
            Tema.Redonda(g, new RectangleF(56, 56, 248, 170), 8, Caja);
            Tema.Redonda(g, new RectangleF(58, 80, 244, 144), 6, Tema.Panel);
            Tema.Titulo(g, "RB4InstrumentMapper", 12, Tema.Gris, new RectangleF(68, 58, 200, 22), StringAlignment.Near);
            for (int i = 0; i < 3; i++) Tema.Circulo(g, 262 + i * 13, 68, 4, i == 2 ? Tema.Marca : Borde);
            RectangleF b = new RectangleF(112, 118, 136, 40);
            Tema.Redonda(g, b, 8, pulsado ? Tema.RojoOscuro : Tema.Marca);
            Tema.Titulo(g, boton, 16, Color.White, b, StringAlignment.Center);
        }

        static void Instalar(Graphics g, float t)
        {
            bool pulsado = t > 1.1f;
            Programa_(g, L.T("Instalar", "Install"), pulsado);
            float avance = Tramo(t, 1.2f, 2.8f);
            Tema.Redonda(g, new RectangleF(84, 182, 192, 8), 4, Tema.Control);
            if (avance > 0.03f) Tema.Redonda(g, new RectangleF(84, 182, 192 * avance, 8), 4, avance > 0.98f ? Tema.Bien : Tema.Cian);
            float v = Tramo(t, 0.3f, 1.05f);
            if (t < 2.0f) Cursor_(g, 292 - 100 * v, 232 - 94 * v);
            if (t > 1.05f && t < 1.7f) Chispa(g, 192, 138, (t - 1.05f) / 0.65f, Color.White);
        }

        static void PulsarStart(Graphics g, float t)
        {
            bool pulsado = t > 1.0f;
            Programa_(g, "Start", pulsado);
            float v = Tramo(t, 0.2f, 0.95f);
            if (t < 1.5f) Cursor_(g, 292 - 100 * v, 232 - 94 * v);
            if (t > 0.95f && t < 1.6f) Chispa(g, 192, 138, (t - 0.95f) / 0.65f, Color.White);
            Palomita(g, 180, 192, 18, Tramo(t, 1.4f, 1.8f));
        }

        // ================================ Wii ================================
        // control visto de frente. luces: bit por cada una de las cuatro
        static void Control(Graphics g, float x, float y, int luces)
        {
            Tema.Redonda(g, new RectangleF(x + 4, y + 5, 46, 150), 12, Color.FromArgb(120, 0, 0, 0));
            Tema.Redonda(g, new RectangleF(x, y, 46, 150), 12, Blanco);
            using (SolidBrush b = new SolidBrush(Caja))
            {
                g.FillRectangle(b, x + 19, y + 12, 8, 24);
                g.FillRectangle(b, x + 11, y + 20, 24, 8);
            }
            Tema.Circulo(g, x + 23, y + 52, 8, Borde);
            for (int i = 0; i < 3; i++) Tema.Circulo(g, x + 11 + i * 12, y + 74, 3.5f, Borde);
            Tema.Circulo(g, x + 23, y + 100, 5, Borde);
            Tema.Circulo(g, x + 23, y + 116, 5, Borde);
            for (int i = 0; i < 4; i++)
            {
                bool si = (luces & (1 << i)) != 0;
                if (si) Tema.Circulo(g, x + 9 + i * 9.5f, y + 136, 6, Color.FromArgb(90, Led));
                Tema.Circulo(g, x + 9 + i * 9.5f, y + 136, 2.8f, si ? Led : Borde);
            }
        }

        // paso 1: el conector del instrumento entra en la base del control
        static void WiiConectar(Graphics g, float t)
        {
            float sube = Tramo(t, 0.7f, 1.8f);
            float y = 232 - 36 * sube;
            Cable(g, new PointF(179, y + 18), new PointF(179, y + 72), new PointF(130, 240), new PointF(92, 206));
            Control(g, 156, 52, 0);
            Tema.Redonda(g, new RectangleF(164, y + 4, 30, 22), 5, Color.FromArgb(220, 221, 228));
            Tema.Redonda(g, new RectangleF(170, y - 2, 18, 8), 2, Borde);
            Guitarrita(g, 68, 148, 0.122f, 0); // de donde sale el cable
            if (t > 1.8f) Chispa(g, 179, 202, (t - 1.8f) / 0.8f, Tema.Cian);
            if (t < 1.6f) Flecha(g, 214, 232 - 10 * (float)Math.Abs(Math.Sin(t * 5)), -90);
        }

        // paso 2: el cursor pulsa el botón y la PC empieza a buscar
        static void WiiPulsar(Graphics g, float t)
        {
            Monitor(g, 56, 62, 248, 150);
            bool pulsado = t > 1.35f;
            RectangleF boton = new RectangleF(100, 116, 160, 42);
            Tema.Redonda(g, boton, 8, pulsado ? Tema.RojoOscuro : Tema.Marca);
            Tema.Titulo(g, pulsado ? L.T("Buscando", "Searching") : L.T("Enlazar", "Pair"), 16, Color.White, boton, StringAlignment.Center);
            if (pulsado)
                for (int k = 0; k < 3; k++)
                {
                    float p = (t * 1.1f + k / 3f) % 1;
                    Tema.Aro(g, 180, 137, 30 + 90 * p, Color.FromArgb(Alfa(200 * (1 - p)), Tema.Cian), 2.5f);
                }
            float v = Tramo(t, 0.4f, 1.25f);
            float cx = 290 - 96 * v, cy = 232 - 84 * v;
            if (t > 1.25f && t < 1.9f) Chispa(g, cx, cy, (t - 1.25f) / 0.65f, Color.White);
            Cursor_(g, cx, cy);
        }

        // paso 3: se quita la tapa de las pilas y se presiona el botón rojo
        static void WiiBotonRojo(Graphics g, float t)
        {
            // reverso del control, ampliado
            Tema.Redonda(g, new RectangleF(135, 54, 90, 196), 18, Color.FromArgb(120, 0, 0, 0));
            Tema.Redonda(g, new RectangleF(130, 50, 90, 196), 18, Blanco);
            Tema.Redonda(g, new RectangleF(140, 96, 70, 118), 8, Color.FromArgb(64, 62, 70));
            for (int i = 0; i < 2; i++) // pilas
            {
                float x = 146 + i * 31;
                Tema.Redonda(g, new RectangleF(x, 104, 27, 74), 6, Color.FromArgb(56, 150, 96));
                Tema.Redonda(g, new RectangleF(x + 8, 99, 11, 8), 2, Borde);
                Tema.Titulo(g, "AA", 11, Color.White, new RectangleF(x - 4, 128, 35, 20), StringAlignment.Center);
            }
            bool pulsando = t > 1.3f && (t - 1.3f) % 1.1f < 0.35f;
            if (t > 1.1f)
                for (int k = 0; k < 2; k++)
                {
                    float p = (t * 0.9f + k * 0.5f) % 1;
                    Tema.Aro(g, 175, 196, 13 + 30 * p, Color.FromArgb(Alfa(230 * (1 - p)), Tema.Marca), 2.5f);
                }
            Tema.Circulo(g, 175, 196, 13, Oscuro);
            Tema.Circulo(g, 175, 196, pulsando ? 8 : 10.5f, pulsando ? Tema.RojoOscuro : Color.FromArgb(240, 40, 52));
            // tapa que se desliza hacia abajo
            float abre = Tramo(t, 0.35f, 1.1f);
            if (abre < 1)
            {
                GraphicsState antes = g.Save();
                g.TranslateTransform(130 * abre, 40 * abre);
                Tema.Redonda(g, new RectangleF(138, 94, 74, 122), 8, Color.FromArgb(Alfa(255 * (1 - abre * 0.8f)), 214, 215, 222));
                g.Restore(antes);
            }
            if (t > 1.1f)
            {
                float acerca = pulsando ? 0 : 9;
                Flecha(g, 214 + acerca, 196, 180);
                // luces del frente, parpadeando mientras busca
                int luces = (int)(t * 5) % 2 == 0 ? 15 : 0;
                Tema.Escribir(g, L.T("luces", "lights"), 12, false, Tema.Gris, new RectangleF(262, 94, 80, 18), StringAlignment.Center);
                for (int i = 0; i < 4; i++)
                {
                    if (luces != 0) Tema.Circulo(g, 274 + i * 19, 126, 10, Color.FromArgb(90, Led));
                    Tema.Circulo(g, 274 + i * 19, 126, 5, luces != 0 ? Led : Borde);
                }
            }
        }

        // paso 4: conectado
        static void WiiListo(Graphics g, float t)
        {
            Control(g, 62, 66, 1);
            Monitor(g, 222, 96, 108, 76);
            for (int k = 0; k < 5; k++) // señal que viaja
            {
                float p = (t * 0.8f + k / 5f) % 1;
                Tema.Circulo(g, 118 + 96 * p, 134 - 22 * (float)Math.Sin(p * Math.PI), 4, Color.FromArgb(Alfa(255 * (float)Math.Sin(p * Math.PI)), Tema.Cian));
            }
            Palomita(g, 276, 134, 24, Tramo(t, 0.35f, 0.8f));
            if (t > 0.35f && t < 1.6f) Chispa(g, 276, 134, (t - 0.35f) / 1.25f, Tema.Bien);
            Tema.Titulo(g, L.T("Conectado", "Connected"), 20, Tema.Bien, new RectangleF(0, 218, Ancho, 28), StringAlignment.Center);
        }
    }
}
