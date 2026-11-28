using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WiiGuitarLAGG
{
    // Destellos que se dibujan encima de los instrumentos
    static class Efectos
    {
        static int Alfa(float v) { return Math.Max(0, Math.Min(255, (int)v)); }

        // anillo que crece y chispas
        static void Estallido(Graphics g, float x, float y, Color c, float p, float radio)
        {
            float s = Animador.Suave(p), queda = 1 - p;
            float r = radio + radio * 1.5f * s;
            using (Pen pen = new Pen(Color.FromArgb(Alfa(220 * queda), c), 1 + 4 * queda))
                g.DrawEllipse(pen, x - r, y - r, r * 2, r * 2);
            using (Pen pen = new Pen(Color.FromArgb(Alfa(255 * queda), Color.White), 2.5f * queda + 0.5f))
            {
                pen.StartCap = pen.EndCap = LineCap.Round;
                for (int k = 0; k < 8; k++)
                {
                    double a = Math.PI * 2 * k / 8 + 0.4;
                    float desde = radio + radio * 1.9f * s, hasta = desde + radio * 0.7f * queda;
                    g.DrawLine(pen, x + (float)Math.Cos(a) * desde, y + (float)Math.Sin(a) * desde,
                                    x + (float)Math.Cos(a) * hasta, y + (float)Math.Sin(a) * hasta);
                }
            }
        }

        static void Onda(Graphics g, float x, float y, float rx, float ry, Color c, float p)
        {
            float s = Animador.Suave(p), queda = 1 - p;
            float ax = rx * (1 + 0.55f * s), ay = ry * (1 + 0.75f * s);
            using (Pen pen = new Pen(Color.FromArgb(Alfa(230 * queda), c), 1 + 5 * queda))
                g.DrawEllipse(pen, x - ax, y - ay, ax * 2, ay * 2);
        }

        // notas: avance de cada pulso (verde, rojo, amarillo, azul, naranja) o -1
        public static void Guitarra(Graphics g, float[] notas, float rasgueo)
        {
            for (int i = 0; i < 5; i++)
                if (notas[i] >= 0) Estallido(g, -48 + (610 - i * 32) * 1.42f, 258, Tema.Trastes[i], notas[i], 18);
            if (rasgueo >= 0) Onda(g, 273, 255, 60, 24, Tema.Marca, rasgueo);
        }

        // chispas que recorren el contorno mientras dura el Star Power
        public static void StarPower(Graphics g, float tiempo)
        {
            using (GraphicsPath p = Dibujo.Cuerpo())
            using (Matrix m = new Matrix())
            {
                m.Translate(520 - 400 * 1.42f, 258 - 250 * 1.42f);
                m.Scale(1.42f, 1.42f);
                p.Flatten(m, 0.4f);
                PointF[] pts = p.PathPoints;
                for (int k = 0; k < 16; k++)
                {
                    PointF c = pts[(int)(k * pts.Length / 16f + tiempo * pts.Length * 0.12f) % pts.Length];
                    float t = 3 + 7 * (float)Math.Abs(Math.Sin(tiempo * 5 + k * 1.7));
                    using (SolidBrush b = new SolidBrush(Color.White))
                        g.FillPolygon(b, new PointF[]
                        {
                            new PointF(c.X, c.Y - t), new PointF(c.X + t * 0.28f, c.Y - t * 0.28f), new PointF(c.X + t, c.Y),
                            new PointF(c.X + t * 0.28f, c.Y + t * 0.28f), new PointF(c.X, c.Y + t), new PointF(c.X - t * 0.28f, c.Y + t * 0.28f),
                            new PointF(c.X - t, c.Y), new PointF(c.X - t * 0.28f, c.Y - t * 0.28f)
                        });
                }
            }
        }

        public static void Bateria(Graphics g, float[] notas)
        {
            // posiciones: verde, rojo, amarillo, azul, naranja, pedal
            PointF[] centro = { new PointF(748, 286), new PointF(292, 286), new PointF(336, 148), new PointF(520, 232), new PointF(704, 148), new PointF(882, 402) };
            for (int i = 0; i < 6; i++)
            {
                if (notas[i] < 0) continue;
                Color c = i < 5 ? Tema.Trastes[i] : Color.FromArgb(176, 96, 255);
                bool platillo = i == 2 || i == 4;
                Onda(g, centro[i].X, centro[i].Y, i == 5 ? 60 : 102, i == 5 ? 22 : platillo ? 33 : 50, c, notas[i]);
            }
        }
    }
}
