using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace UniversalPlasticGuitar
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
            using (Pen pen = new Pen(Color.FromArgb(Alfa(220 * queda), c), 2 + 8 * queda))
                g.DrawEllipse(pen, x - r, y - r, r * 2, r * 2);
            using (Pen pen = new Pen(Color.FromArgb(Alfa(255 * queda), Color.White), 5 * queda + 1))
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
            float ax = rx * (1 + 0.4f * s), ay = ry * (1 + 0.5f * s);
            using (Pen pen = new Pen(Color.FromArgb(Alfa(230 * queda), c), 1 + 7 * queda))
                g.DrawEllipse(pen, x - ax, y - ay, ax * 2, ay * 2);
        }

        // sobre la guitarra, en sus coordenadas. notas: avance de cada traste o -1
        public static void Guitarra(Graphics g, float[] notas, float rasgueo, bool live)
        {
            for (int i = 0; i < (live ? 6 : 5); i++)
            {
                if (notas[i] < 0) continue;
                PointF c = Dibujo.CentroTraste(live, i);
                Estallido(g, c.X, c.Y, live ? (i < 3 ? Tema.RojoClaro : Color.White) : Tema.Trastes[i], notas[i], 32);
            }
            if (rasgueo >= 0)
            {
                PointF c = Dibujo.CentroRasgueo(live);
                Onda(g, c.X, c.Y, 130, 52, Tema.Marca, rasgueo);
            }
        }

        // chispas que recorren el contorno mientras dura el Star Power
        public static void StarPower(Graphics g, float tiempo, bool live)
        {
            using (GraphicsPath p = Dibujo.Cuerpo(live))
            {
                p.Flatten(new Matrix(), 0.8f);
                PointF[] pts = p.PathPoints;
                for (int k = 0; k < 14; k++)
                {
                    PointF c = pts[(int)(k * pts.Length / 14f + tiempo * pts.Length * 0.12f) % pts.Length];
                    float t = 8 + 17 * (float)Math.Abs(Math.Sin(tiempo * 5 + k * 1.7));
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
            for (int i = 0; i < 6; i++)
            {
                if (notas[i] < 0) continue;
                PointF c = Dibujo.CentroPieza(i);
                float r = Dibujo.RadioPieza(i);
                Onda(g, c.X, c.Y, i == 5 ? 190 : r, i == 5 ? 28 : r, Dibujo.ColorPieza(i), notas[i]);
            }
        }
    }
}
