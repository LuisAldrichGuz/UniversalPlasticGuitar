using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace WiiGuitarLAGG
{
    // Utilidades de dibujo y la guitarra en vivo
    static class Dibujo
    {
        public static readonly Color Fondo = Color.FromArgb(13, 13, 18);
        public static readonly Color Tarjeta = Color.FromArgb(24, 24, 32);
        public static readonly Color Borde = Color.FromArgb(44, 44, 58);
        public static readonly Color Texto = Color.FromArgb(236, 236, 242);
        public static readonly Color Tenue = Color.FromArgb(140, 140, 160);
        public static readonly Color Rojo = Color.FromArgb(232, 48, 66);
        public static readonly Color Bien = Color.FromArgb(72, 222, 132);
        public static readonly Color Cian = Color.FromArgb(70, 220, 255);

        public static readonly Color[] Trastes =
        {
            Color.FromArgb(46, 204, 85), Color.FromArgb(240, 52, 52), Color.FromArgb(255, 212, 36),
            Color.FromArgb(40, 132, 255), Color.FromArgb(255, 138, 20)
        };

        public static GraphicsPath Redondo(RectangleF r, float radio)
        {
            GraphicsPath p = new GraphicsPath();
            float d = Math.Min(radio * 2, Math.Min(r.Width, r.Height));
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Caja(Graphics g, RectangleF r, float radio, Color relleno, Color borde, float grosor)
        {
            using (GraphicsPath p = Redondo(r, radio))
            {
                using (SolidBrush b = new SolidBrush(relleno)) g.FillPath(b, p);
                if (grosor > 0) using (Pen pen = new Pen(borde, grosor)) g.DrawPath(pen, p);
            }
        }

        public static void Escribir(Graphics g, string s, float tam, bool negrita, Color c, RectangleF r, StringAlignment h)
        {
            using (Font f = new Font("Segoe UI", tam, negrita ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
            using (SolidBrush b = new SolidBrush(c))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = h;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.DrawString(s, f, b, r, sf);
            }
        }

        static void Circulo(Graphics g, float x, float y, float radio, Color c)
        {
            using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, x - radio, y - radio, radio * 2, radio * 2);
        }

        static void Aro(Graphics g, float x, float y, float radio, Color c, float grosor)
        {
            using (Pen p = new Pen(c, grosor)) g.DrawEllipse(p, x - radio, y - radio, radio * 2, radio * 2);
        }

        static GraphicsPath Cuerpo()
        {
            PointF[] pts =
            {
                new PointF(600, 226), new PointF(612, 182), new PointF(652, 158), new PointF(704, 162),
                new PointF(748, 184), new PointF(800, 160), new PointF(866, 126), new PointF(940, 148),
                new PointF(984, 212), new PointF(990, 292), new PointF(962, 368), new PointF(894, 410),
                new PointF(812, 400), new PointF(756, 362), new PointF(722, 350), new PointF(694, 362),
                new PointF(672, 388), new PointF(662, 352), new PointF(646, 316), new PointF(616, 298),
                new PointF(598, 290)
            };
            GraphicsPath p = new GraphicsPath();
            p.AddClosedCurve(pts, 0.45f);
            return p;
        }

        static void BotonChico(Graphics g, float x, float y, string signo, string nombre, bool activo, Color c)
        {
            if (activo) { Circulo(g, x, y, 28, Color.FromArgb(70, c)); Circulo(g, x, y, 22, Color.FromArgb(120, c)); }
            Circulo(g, x, y + 2, 17, Color.FromArgb(90, 0, 0, 0));
            Circulo(g, x, y, 16, activo ? c : Color.FromArgb(225, 226, 232));
            Aro(g, x, y, 16, Color.FromArgb(90, 90, 100), 2);
            Escribir(g, signo, 22, true, Color.FromArgb(25, 25, 30), new RectangleF(x - 20, y - 22, 40, 40), StringAlignment.Center);
            Escribir(g, nombre, 10, true, Color.White, new RectangleF(x - 35, y + 18, 70, 16), StringAlignment.Center);
        }

        // un parche o platillo de la batería, visto un poco desde arriba
        static void Parche(Graphics g, float x, float y, float rx, float ry, Color c, bool golpe, bool platillo, string etiqueta)
        {
            if (golpe)
                for (int k = 4; k >= 1; k--)
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(36, c)))
                        g.FillEllipse(b, x - rx - k * 7, y - ry - k * 5, (rx + k * 7) * 2, (ry + k * 5) * 2);
            float hundido = golpe ? 4 : 0;
            if (platillo)
            {
                using (Pen p = new Pen(Color.FromArgb(120, 122, 134), 5)) g.DrawLine(p, x, y, x, 392);
            }
            else
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(34, 34, 42)))
                {
                    g.FillEllipse(b, x - rx, y - ry + 22, rx * 2, ry * 2);
                    g.FillRectangle(b, x - rx, y, rx * 2, 22);
                }
            }
            y += hundido;
            using (SolidBrush b = new SolidBrush(golpe ? c : Color.FromArgb(255, c.R * 2 / 5, c.G * 2 / 5, c.B * 2 / 5)))
                g.FillEllipse(b, x - rx, y - ry, rx * 2, ry * 2);
            using (Pen p = new Pen(golpe ? Color.White : c, platillo ? 3 : 7)) g.DrawEllipse(p, x - rx, y - ry, rx * 2, ry * 2);
            if (platillo)
            {
                using (Pen p = new Pen(Color.FromArgb(90, Color.White), 1.5f))
                {
                    g.DrawEllipse(p, x - rx * 0.66f, y - ry * 0.66f, rx * 1.32f, ry * 1.32f);
                    g.DrawEllipse(p, x - rx * 0.36f, y - ry * 0.36f, rx * 0.72f, ry * 0.72f);
                }
                Circulo(g, x, y, 7, Color.FromArgb(214, 216, 226));
            }
            Escribir(g, etiqueta, 16, true, golpe ? Color.FromArgb(20, 20, 24) : Color.White,
                     new RectangleF(x - rx, y + (platillo ? 8 : -12), rx * 2, 24), StringAlignment.Center);
        }

        // etiquetas: verde, rojo, amarillo, azul, naranja, pedal
        public static void Bateria(Graphics g, Estado e, string[] etiquetas)
        {
            // bombo con el pedal
            bool pedal = e.Brilla(5, e.Pedal);
            if (pedal) Circulo(g, 520, 342, 88, Color.FromArgb(50, 190, 120, 255));
            Circulo(g, 520, 342, 76, Color.FromArgb(34, 34, 42));
            Circulo(g, 520, 342, 63, pedal ? Color.FromArgb(180, 110, 255) : Color.FromArgb(58, 40, 78));
            Aro(g, 520, 342, 76, pedal ? Color.White : Color.FromArgb(180, 182, 192), 4);
            Escribir(g, "LAGG", 28, true, Color.White, new RectangleF(450, 314, 140, 36), StringAlignment.Center);
            Escribir(g, "PEDAL  " + etiquetas[5], 12, true, Color.White, new RectangleF(450, 354, 140, 20), StringAlignment.Center);

            // platillos arriba, tambores abajo
            Parche(g, 285, 168, 105, 37, Trastes[2], e.Brilla(2, e.Amarillo), true, etiquetas[2]);
            Parche(g, 755, 168, 105, 37, Trastes[4], e.Brilla(4, e.Naranja), true, etiquetas[4]);
            Parche(g, 210, 300, 98, 44, Trastes[1], e.Brilla(1, e.Rojo), false, etiquetas[1]);
            Parche(g, 520, 186, 92, 40, Trastes[3], e.Brilla(3, e.Azul), false, etiquetas[3]);
            Parche(g, 832, 300, 98, 44, Trastes[0], e.Brilla(0, e.Verde), false, etiquetas[0]);

            // + y − y joystick
            BotonChico(g, 60, 150, "−", "STAR", e.Menos, Cian);
            BotonChico(g, 60, 222, "+", "START", e.Mas, Color.White);
            Circulo(g, 968, 140, 28, Color.FromArgb(18, 18, 22));
            Aro(g, 968, 140, 28, Color.FromArgb(180, 182, 192), 3);
            Circulo(g, 968 + (e.StickX - 32) * 15 / 32f, 140 - (e.StickY - 32) * 15 / 32f, 12, Color.FromArgb(210, 212, 222));
        }

        // etiquetas: texto bajo cada traste (la tecla o el botón que manda)
        public static void Guitarra(Graphics g, Estado e, string[] etiquetas)
        {
            bool estrella = e.Menos || e.Inclinada;

            using (GraphicsPath cuerpo = Cuerpo())
            {
                // sombra y aura de Star Power
                using (Matrix m = new Matrix())
                using (GraphicsPath sombra = (GraphicsPath)cuerpo.Clone())
                {
                    m.Translate(0, 10);
                    sombra.Transform(m);
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(110, 0, 0, 0))) g.FillPath(b, sombra);
                }
                if (estrella)
                    for (int i = 5; i >= 1; i--)
                        using (Pen p = new Pen(Color.FromArgb(34, Cian), i * 9)) { p.LineJoin = LineJoin.Round; g.DrawPath(p, cuerpo); }

                // clavijero
                PointF[] cabeza =
                {
                    new PointF(46, 206), new PointF(100, 214), new PointF(170, 230), new PointF(170, 290),
                    new PointF(100, 306), new PointF(46, 314), new PointF(62, 260)
                };
                for (int i = 0; i < 3; i++)
                {
                    float x = 72 + i * 32;
                    using (Pen p = new Pen(Color.FromArgb(180, 182, 192), 5))
                    {
                        g.DrawLine(p, x, 222, x - 4, 193 + i * 4);
                        g.DrawLine(p, x, 298, x - 4, 327 - i * 4);
                    }
                    Circulo(g, x - 4, 191 + i * 4, 8, Color.FromArgb(214, 216, 224));
                    Circulo(g, x - 4, 329 - i * 4, 8, Color.FromArgb(214, 216, 224));
                }
                using (SolidBrush b = new SolidBrush(Color.FromArgb(22, 22, 26))) g.FillPolygon(b, cabeza);
                using (Pen p = new Pen(Color.FromArgb(232, 220, 190), 2)) g.DrawPolygon(p, cabeza);
                Escribir(g, "LAGG", 21, true, Color.FromArgb(232, 220, 190), new RectangleF(70, 244, 96, 32), StringAlignment.Center);

                // mástil
                RectangleF mastil = new RectangleF(168, 228, 470, 64);
                using (LinearGradientBrush b = new LinearGradientBrush(mastil, Color.FromArgb(92, 52, 30), Color.FromArgb(48, 26, 16), 90f))
                    g.FillRectangle(b, mastil);
                using (Pen p = new Pen(Color.FromArgb(232, 220, 190), 3))
                {
                    g.DrawLine(p, 168, 228, 625, 228);
                    g.DrawLine(p, 168, 292, 625, 292);
                    g.DrawLine(p, 171, 228, 171, 292);
                }
                using (Pen p = new Pen(Color.FromArgb(150, 160, 160, 170), 3))
                    for (int i = 1; i <= 6; i++) g.DrawLine(p, 180 + i * 75, 229, 180 + i * 75, 291);

                // cuerpo
                using (PathGradientBrush b = new PathGradientBrush(cuerpo))
                {
                    b.CenterPoint = new PointF(805, 262);
                    ColorBlend mezcla = new ColorBlend();
                    mezcla.Colors = new Color[] { Color.FromArgb(40, 6, 10), Color.FromArgb(150, 12, 28), Color.FromArgb(238, 62, 54) };
                    mezcla.Positions = new float[] { 0f, 0.35f, 1f };
                    b.InterpolationColors = mezcla;
                    g.FillPath(b, cuerpo);
                }
                using (Pen p = new Pen(estrella ? Cian : Color.FromArgb(236, 224, 196), 5)) { p.LineJoin = LineJoin.Round; g.DrawPath(p, cuerpo); }
            }

            // golpeador y puente
            Caja(g, new RectangleF(652, 196, 120, 132), 26, Color.FromArgb(232, 18, 18, 22), Color.FromArgb(236, 224, 196), 2);
            Caja(g, new RectangleF(858, 238, 16, 46), 5, Color.FromArgb(200, 202, 212), Color.FromArgb(110, 110, 120), 1.5f);

            // cuerdas
            for (int i = 0; i < 6; i++)
            {
                float y = 239 + i * 8.4f;
                using (Pen p = new Pen(Color.FromArgb(125, 220, 220, 232), 1f)) g.DrawLine(p, 106, y, 866, y);
            }

            // trastes
            bool[] activos = { e.Verde, e.Rojo, e.Amarillo, e.Azul, e.Naranja };
            for (int i = 0; i < 5; i++)
            {
                RectangleF r = new RectangleF(196 + i * 75, 234, 52, 52);
                Color c = Trastes[i];
                if (activos[i])
                {
                    for (int k = 4; k >= 1; k--)
                        Caja(g, RectangleF.Inflate(r, k * 6, k * 6), 14 + k * 5, Color.FromArgb(34, c), c, 0);
                    Caja(g, r, 13, c, Color.White, 3);
                    Caja(g, new RectangleF(r.X + 10, r.Y + 7, r.Width - 20, 12), 6, Color.FromArgb(170, 255, 255, 255), c, 0);
                }
                else
                {
                    Caja(g, new RectangleF(r.X, r.Y + 3, r.Width, r.Height), 13, Color.FromArgb(120, 0, 0, 0), c, 0);
                    Caja(g, r, 13, Color.FromArgb(255, c.R * 2 / 5, c.G * 2 / 5, c.B * 2 / 5), c, 3);
                }
                Escribir(g, etiquetas[i], 15, true, activos[i] ? c : Tenue, new RectangleF(r.X - 11, 312, r.Width + 22, 22), StringAlignment.Center);
            }

            // barra de rasgueo
            float dy = e.Arriba ? -10 : e.Abajo ? 10 : 0;
            Caja(g, new RectangleF(693, 206, 38, 112), 18, Color.FromArgb(8, 8, 10), Color.FromArgb(80, 80, 92), 2);
            if (e.Arriba || e.Abajo)
                Caja(g, new RectangleF(683, 206 + dy - 8, 58, 128), 26, Color.FromArgb(60, 255, 255, 255), Color.White, 0);
            Caja(g, new RectangleF(698, 222 + dy, 28, 80), 12, e.Arriba || e.Abajo ? Color.White : Color.FromArgb(170, 172, 182), Color.FromArgb(70, 70, 80), 2);
            Escribir(g, "▲", 15, true, e.Arriba ? Color.White : Tenue, new RectangleF(740, 212, 26, 22), StringAlignment.Center);
            Escribir(g, "▼", 15, true, e.Abajo ? Color.White : Tenue, new RectangleF(740, 290, 26, 22), StringAlignment.Center);

            // + y −
            BotonChico(g, 802, 196, "−", "STAR", estrella, Cian);
            BotonChico(g, 866, 188, "+", "START", e.Mas, Color.White);

            // joystick
            float jx = 930, jy = 244;
            Circulo(g, jx, jy, 30, Color.FromArgb(18, 18, 22));
            Aro(g, jx, jy, 30, Color.FromArgb(180, 182, 192), 3);
            float px = jx + (e.StickX - 32) * 17 / 32f, py = jy - (e.StickY - 32) * 17 / 32f;
            Circulo(g, px, py, 14, Color.FromArgb(210, 212, 222));
            Circulo(g, px, py, 7, Color.FromArgb(120, 122, 134));

            // palanca de whammy
            double ang = (30 - e.Whammy * 0.36) * Math.PI / 180;
            PointF eje = new PointF(838, 322);
            PointF punta = new PointF(eje.X + (float)(Math.Cos(ang) * 122), eje.Y + (float)(Math.Sin(ang) * 122));
            using (Pen p = new Pen(Color.FromArgb(120, 0, 0, 0), 12))
            {
                p.StartCap = p.EndCap = LineCap.Round;
                g.DrawLine(p, eje.X, eje.Y + 6, punta.X, punta.Y + 6);
            }
            using (Pen p = new Pen(Color.FromArgb(214, 216, 226), 10)) { p.StartCap = p.EndCap = LineCap.Round; g.DrawLine(p, eje, punta); }
            Circulo(g, punta.X, punta.Y, 10, e.Whammy > 0 ? Cian : Color.FromArgb(240, 240, 246));
            Circulo(g, eje.X, eje.Y, 13, Color.FromArgb(180, 182, 192));
            Circulo(g, eje.X, eje.Y, 5, Color.FromArgb(70, 72, 82));
            Escribir(g, "WHAMMY " + e.Whammy + "%", 11, true, Color.White, new RectangleF(782, 370, 112, 18), StringAlignment.Center);
        }
    }
}
