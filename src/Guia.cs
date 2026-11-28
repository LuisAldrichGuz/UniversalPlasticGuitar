using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WiiGuitarLAGG
{
    // Animación paso a paso de cómo enlazar el control. Se usa en la pestaña Conexión
    // y para generar el GIF de la documentación. Lienzo propio de 360 x 270.
    static class Guia
    {
        public const float Ancho = 360, Alto = 270, Duracion = 12f;

        static readonly Color Blanco = Color.FromArgb(240, 240, 244);
        static readonly Color Borde = Color.FromArgb(160, 162, 172);
        static readonly Color Oscuro = Color.FromArgb(18, 16, 19);
        static readonly Color Led = Color.FromArgb(70, 150, 255);

        // avance de 0 a 1 entre dos momentos, con frenado al final
        static float Tramo(float t, float desde, float hasta)
        {
            return Animador.Suave((t - desde) / (hasta - desde));
        }

        static int Alfa(float v) { return Math.Max(0, Math.Min(255, (int)v)); }

        // tiempo en segundos; se repite solo
        public static void Dibujar(Graphics g, RectangleF area, float tiempo)
        {
            float t = tiempo % Duracion;
            int paso = t < 3.2f ? 0 : t < 5.8f ? 1 : t < 9.4f ? 2 : 3;
            float inicio = paso == 0 ? 0 : paso == 1 ? 3.2f : paso == 2 ? 5.8f : 9.4f;
            float local = t - inicio;

            GraphicsState antes = g.Save();
            float escala = Math.Min(area.Width / Ancho, area.Height / Alto);
            g.TranslateTransform(area.X + (area.Width - Ancho * escala) / 2, area.Y + (area.Height - Alto * escala) / 2);
            g.ScaleTransform(escala, escala);
            Tema.Forma(g, Tema.Cortada(new RectangleF(0, 0, Ancho, Alto), 14), Tema.Fondo, 0);
            using (GraphicsPath recorte = Tema.Cortada(new RectangleF(0, 0, Ancho, Alto), 14)) g.SetClip(recorte, CombineMode.Intersect);

            GraphicsState escena = g.Save();
            g.TranslateTransform(260 * (1 - Tramo(local, 0, 0.35f)), 0); // cada paso entra desde la derecha
            if (paso == 0) Conectar(g, local);
            else if (paso == 1) Pulsar(g, local);
            else if (paso == 2) BotonRojo(g, local);
            else Listo(g, local);
            g.Restore(escena);

            // rótulo del paso
            string[] textos =
            {
                "Conecta el instrumento al control", "Pulsa Enlazar en la app",
                "Presiona el botón rojo", "¡Listo! La luz se queda fija"
            };
            Color ficha = paso == 3 ? Tema.Bien : Tema.Marca;
            Tema.Forma(g, Tema.Para(new RectangleF(12, 12, 34, 28), 7), ficha, 3);
            Tema.Titulo(g, paso == 3 ? "ok" : (paso + 1).ToString(), 15, paso == 3 ? Oscuro : Color.White,
                        new RectangleF(12, 12, 34, 27), StringAlignment.Center, 0);
            Tema.Escribir(g, textos[paso], 15, true, Color.White, new RectangleF(54, 12, 300, 28), StringAlignment.Near);

            // avance por pasos
            float[] cortes = { 0, 3.2f, 5.8f, 9.4f, Duracion };
            for (int i = 0; i < 4; i++)
            {
                RectangleF r = new RectangleF(14 + i * 84, Alto - 14, 78, 7);
                Tema.Forma(g, Tema.Para(r, 3), Tema.Control, 0);
                float lleno = Math.Max(0, Math.Min(1, (t - cortes[i]) / (cortes[i + 1] - cortes[i])));
                if (lleno > 0.04f) Tema.Forma(g, Tema.Para(new RectangleF(r.X, r.Y, r.Width * lleno, r.Height), 3), i == 3 ? Tema.Bien : Tema.Marca, 0);
            }
            g.Restore(antes);
        }

        // control visto de frente. luces: bit por cada una de las cuatro
        static void Control(Graphics g, float x, float y, int luces)
        {
            Tema.Redonda(g, new RectangleF(x + 4, y + 5, 46, 150), 12, Color.FromArgb(120, 0, 0, 0));
            Tema.Redonda(g, new RectangleF(x, y, 46, 150), 12, Blanco);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(70, 70, 78)))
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
        static void Conectar(Graphics g, float t)
        {
            float sube = Tramo(t, 0.7f, 1.8f);
            float y = 232 - 36 * sube;
            using (Pen p = new Pen(Color.FromArgb(92, 88, 100), 7))
            {
                p.StartCap = p.EndCap = LineCap.Round;
                g.DrawBezier(p, 179, y + 18, 179, y + 72, 130, 236, 66, 226);
            }
            Control(g, 156, 52, 0);
            Tema.Redonda(g, new RectangleF(164, y + 4, 30, 22), 5, Color.FromArgb(220, 221, 228));
            Tema.Redonda(g, new RectangleF(170, y - 2, 18, 8), 2, Borde);
            Guitarrita(g, 62, 200); // de donde sale el cable
            if (t > 1.8f) Chispa(g, 179, 202, (t - 1.8f) / 0.8f, Tema.Cian);
            if (t < 1.6f) Flecha(g, 214, 232 - 10 * (float)Math.Abs(Math.Sin(t * 5)), -90);
        }

        // la guitarra en pequeño, con el mástil hacia arriba
        static void Guitarrita(Graphics g, float x, float y)
        {
            GraphicsState antes = g.Save();
            g.TranslateTransform(x, y);
            g.RotateTransform(-90);
            g.ScaleTransform(0.27f, 0.27f);
            g.TranslateTransform(-218, -250);
            using (GraphicsPath cuerpo = Dibujo.Cuerpo())
            {
                using (SolidBrush b = new SolidBrush(Blanco)) g.FillPath(b, cuerpo);
                using (Pen p = new Pen(Borde, 5)) g.DrawPath(p, cuerpo);
            }
            using (SolidBrush b = new SolidBrush(Color.FromArgb(62, 58, 70)))
            {
                g.FillRectangle(b, 312, 229, 332, 41);
                g.FillPolygon(b, new PointF[]
                {
                    new PointF(636, 229), new PointF(660, 214), new PointF(729, 222), new PointF(715, 250),
                    new PointF(729, 280), new PointF(660, 286), new PointF(636, 270)
                });
            }
            for (int i = 0; i < 5; i++)
                using (SolidBrush b = new SolidBrush(Tema.Trastes[i])) g.FillRectangle(b, 590 - i * 36, 236, 22, 27);
            Tema.Redonda(g, new RectangleF(180, 236, 90, 28), 14, Oscuro);
            g.Restore(antes);
        }

        // paso 2: el cursor pulsa el botón y la PC empieza a buscar
        static void Pulsar(Graphics g, float t)
        {
            Tema.Redonda(g, new RectangleF(56, 62, 248, 150), 8, Color.FromArgb(70, 72, 80));
            Tema.Redonda(g, new RectangleF(64, 70, 232, 134), 4, Tema.Panel);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(70, 72, 80)))
            {
                g.FillRectangle(b, 164, 212, 32, 18);
                g.FillRectangle(b, 132, 228, 96, 8);
            }
            bool pulsado = t > 1.35f;
            RectangleF boton = new RectangleF(104, 116, 152, 42);
            Tema.Forma(g, Tema.Para(boton, 8), pulsado ? Tema.RojoOscuro : Tema.Marca, 4);
            Tema.Titulo(g, pulsado ? "Buscando" : "Enlazar", 17, Color.White, boton, StringAlignment.Center, 2);
            if (pulsado)
                for (int k = 0; k < 3; k++)
                {
                    float p = (t * 1.1f + k / 3f) % 1;
                    Tema.Aro(g, 180, 137, 30 + 90 * p, Color.FromArgb(Alfa(200 * (1 - p)), Tema.Cian), 2.5f);
                }
            float v = Tramo(t, 0.4f, 1.25f);
            float cx = 290 - 96 * v, cy = 232 - 84 * v;
            if (t > 1.25f && t < 1.9f) Chispa(g, cx, cy, (t - 1.25f) / 0.65f, Color.White);
            PointF[] cursor =
            {
                new PointF(cx, cy), new PointF(cx, cy + 27), new PointF(cx + 7, cy + 21), new PointF(cx + 12, cy + 31),
                new PointF(cx + 18, cy + 28), new PointF(cx + 13, cy + 18), new PointF(cx + 21, cy + 18)
            };
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillPolygon(b, cursor);
            using (Pen p = new Pen(Oscuro, 2)) g.DrawPolygon(p, cursor);
        }

        // paso 3: se quita la tapa de las pilas y se presiona el botón rojo
        static void BotonRojo(Graphics g, float t)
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
                Tema.Titulo(g, "AA", 11, Color.White, new RectangleF(x - 4, 128, 35, 20), StringAlignment.Center, 0);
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
                Tema.Escribir(g, "luces", 12, false, Tema.Gris, new RectangleF(262, 94, 80, 18), StringAlignment.Center);
                for (int i = 0; i < 4; i++)
                {
                    if (luces != 0) Tema.Circulo(g, 274 + i * 19, 126, 10, Color.FromArgb(90, Led));
                    Tema.Circulo(g, 274 + i * 19, 126, 5, luces != 0 ? Led : Borde);
                }
            }
        }

        // paso 4: conectado
        static void Listo(Graphics g, float t)
        {
            Control(g, 62, 66, 1);
            Tema.Redonda(g, new RectangleF(222, 96, 108, 76), 6, Color.FromArgb(70, 72, 80));
            Tema.Redonda(g, new RectangleF(228, 102, 96, 64), 3, Tema.Panel);
            using (SolidBrush b = new SolidBrush(Color.FromArgb(70, 72, 80)))
            {
                g.FillRectangle(b, 266, 172, 20, 12);
                g.FillRectangle(b, 246, 182, 60, 6);
            }
            for (int k = 0; k < 5; k++) // señal que viaja
            {
                float p = (t * 0.8f + k / 5f) % 1;
                Tema.Circulo(g, 118 + 96 * p, 134 - 22 * (float)Math.Sin(p * Math.PI), 4, Color.FromArgb(Alfa(255 * (float)Math.Sin(p * Math.PI)), Tema.Cian));
            }
            float v = Tramo(t, 0.35f, 0.8f);
            if (v > 0)
            {
                Tema.Circulo(g, 276, 134, 24 * v, Tema.Bien);
                using (Pen p = new Pen(Oscuro, 6))
                {
                    p.StartCap = p.EndCap = LineCap.Round;
                    p.LineJoin = LineJoin.Round;
                    if (v > 0.6f) g.DrawLines(p, new PointF[] { new PointF(265, 134), new PointF(273, 143), new PointF(289, 125) });
                }
                if (t < 1.6f) Chispa(g, 276, 134, (t - 0.35f) / 1.25f, Tema.Bien);
            }
            Tema.Titulo(g, "Conectado", 20, Tema.Bien, new RectangleF(0, 218, Ancho, 26), StringAlignment.Center, 3);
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
    }
}
