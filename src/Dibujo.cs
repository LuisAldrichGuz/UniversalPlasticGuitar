using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WiiGuitarLAGG
{
    // Los instrumentos en vivo, con la distribución de los reales
    static class Dibujo
    {
        static Color Mezcla(Color a, Color b, float t)
        {
            return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        static readonly Color Negro = Color.FromArgb(18, 16, 19);
        static readonly Color Negro2 = Color.FromArgb(38, 35, 40);
        static readonly Color Plata = Color.FromArgb(186, 188, 198);
        static readonly Color Jugador = Color.FromArgb(70, 150, 255);

        // ====================== Guitarra Les Paul de Wii ======================
        // Se dibuja con las medidas tomadas de una guitarra real (vista de frente, clavijero a la derecha)
        // y se amplía para llenar la tarjeta.
        const float Escala = 1.42f;

        public static GraphicsPath Cuerpo()
        {
            PointF[] pts =
            {
                new PointF(322, 228), new PointF(357, 224), new PointF(362, 202), new PointF(350, 178),
                new PointF(325, 164), new PointF(295, 162), new PointF(266, 170), new PointF(240, 164),
                new PointF(212, 146), new PointF(176, 138), new PointF(137, 143), new PointF(104, 160),
                new PointF(82, 190), new PointF(73, 228), new PointF(74, 268), new PointF(86, 306),
                new PointF(112, 334), new PointF(147, 354), new PointF(188, 362), new PointF(226, 354),
                new PointF(256, 334), new PointF(286, 318), new PointF(314, 319), new PointF(337, 327),
                new PointF(327, 314), new PointF(319, 298), new PointF(319, 282), new PointF(330, 272),
                new PointF(354, 268), new PointF(330, 250)
            };
            GraphicsPath p = new GraphicsPath();
            p.AddClosedCurve(pts, 0.38f);
            return p;
        }

        // los botones de traste reales son piezas negras en forma de U con el borde de color
        static GraphicsPath Traste(float x)
        {
            GraphicsPath p = new GraphicsPath();
            p.AddLine(x, 235, x, 251);
            p.AddArc(x, 238, 24, 26, 180, -180);
            p.AddLine(x + 24, 251, x + 24, 235);
            p.CloseFigure();
            return p;
        }

        static PointF Polar(PointF centro, double grados, float largo)
        {
            double a = grados * Math.PI / 180;
            return new PointF(centro.X + (float)Math.Cos(a) * largo, centro.Y + (float)Math.Sin(a) * largo);
        }

        static void Linea(Graphics g, PointF a, PointF b, Color c, float grosor)
        {
            using (Pen p = new Pen(c, grosor)) { p.StartCap = p.EndCap = LineCap.Round; g.DrawLine(p, a, b); }
        }

        // whammy: 0..100 ya suavizado; jugador: 0..3; etiquetas: verde, rojo, amarillo, azul, naranja
        public static void Guitarra(Graphics g, Estado e, float whammy, string[] etiquetas, int jugador)
        {
            bool estrella = e.Menos || e.Inclinada;
            GraphicsState antes = g.Save();
            g.TranslateTransform(520 - 400 * Escala, 258 - 250 * Escala);
            g.ScaleTransform(Escala, Escala);

            // cuerpo blanco con canto negro, sombra dura y aura de Star Power
            using (GraphicsPath cuerpo = Cuerpo())
            {
                if (estrella)
                    for (int i = 5; i >= 1; i--)
                        using (Pen p = new Pen(Color.FromArgb(40, Tema.Cian), i * 7)) { p.LineJoin = LineJoin.Round; g.DrawPath(p, cuerpo); }
                using (GraphicsPath s = (GraphicsPath)cuerpo.Clone())
                using (Matrix m = new Matrix())
                {
                    m.Translate(6, 7);
                    s.Transform(m);
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(170, 109, 0, 18))) g.FillPath(b, s);
                }
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(70, 130, 300, 240),
                           Color.FromArgb(252, 251, 247), Color.FromArgb(212, 209, 204), 75f))
                    g.FillPath(b, cuerpo);
                using (Pen p = new Pen(estrella ? Tema.Cian : Negro, 5)) { p.LineJoin = LineJoin.Round; g.DrawPath(p, cuerpo); }
            }

            // mástil
            using (SolidBrush b = new SolidBrush(Negro)) g.FillRectangle(b, 312, 229, 332, 41);
            using (Pen p = new Pen(Color.FromArgb(52, 48, 55), 1.5f))
                for (float x = 330; x < 462; x += 17) g.DrawLine(p, x, 230, x - (x - 330) * 0.01f, 269);
            using (Pen p = new Pen(Plata, 2)) g.DrawLine(p, 636, 230, 636, 269);

            // clavijero
            PointF[] cabeza =
            {
                new PointF(636, 229), new PointF(651, 218), new PointF(673, 222), new PointF(700, 215), new PointF(729, 223),
                new PointF(720, 250), new PointF(729, 281), new PointF(700, 286), new PointF(673, 278), new PointF(651, 282),
                new PointF(636, 270)
            };
            using (SolidBrush b = new SolidBrush(Negro)) g.FillPolygon(b, cabeza);
            using (Pen p = new Pen(Negro2, 1.5f)) g.DrawPolygon(p, cabeza);
            for (int i = 0; i < 3; i++)
                foreach (float y in new float[] { 231, 269 })
                {
                    Tema.Circulo(g, 662 + i * 23, y, 5.5f, Negro2);
                    Tema.Circulo(g, 660.5f + i * 23, y - 1.5f, 2, Plata);
                }

            // trastes: de la punta hacia el cuerpo, verde, rojo, amarillo, azul y naranja
            bool[] activos = { e.Verde, e.Rojo, e.Amarillo, e.Azul, e.Naranja };
            for (int i = 0; i < 5; i++)
            {
                float x = 598 - i * 32;
                Color c = Tema.Trastes[i];
                using (GraphicsPath p = Traste(x))
                {
                    if (activos[i])
                    {
                        for (int k = 4; k >= 1; k--)
                            using (Pen aura = new Pen(Color.FromArgb(50, c), k * 5)) { aura.LineJoin = LineJoin.Round; g.DrawPath(aura, p); }
                        using (SolidBrush b = new SolidBrush(c)) g.FillPath(b, p);
                        using (Pen pen = new Pen(Color.White, 2)) g.DrawPath(pen, p);
                        Tema.Redonda(g, new RectangleF(x + 5, 239, 14, 5), 2.5f, Color.FromArgb(180, 255, 255, 255));
                    }
                    else
                    {
                        using (SolidBrush b = new SolidBrush(Mezcla(Negro, c, 0.16f))) g.FillPath(b, p);
                        using (Pen pen = new Pen(c, 2.6f)) { pen.LineJoin = LineJoin.Round; g.DrawPath(pen, p); }
                    }
                }
                Tema.Titulo(g, etiquetas[i], 11, activos[i] ? c : Tema.Tenue, new RectangleF(x - 8, 274, 40, 18), StringAlignment.Center, 0);
            }

            // hueco superior donde va el control, con sus luces de jugador
            Tema.Redonda(g, new RectangleF(112, 189, 132, 31), 6, Negro);
            Tema.Redonda(g, new RectangleF(125, 197, 24, 15), 3, Color.FromArgb(150, 152, 162));
            Tema.Redonda(g, new RectangleF(147, 195, 92, 19), 5, Color.FromArgb(230, 231, 236));
            for (int i = 0; i < 4; i++)
                Tema.Circulo(g, 163 + i * 12, 204.5f, 3, e.Conectado && i == jugador ? Jugador : Color.FromArgb(150, 152, 160));
            Tema.Aro(g, 226, 204.5f, 5.5f, Color.FromArgb(150, 152, 160), 1.5f);

            // joystick junto al mástil
            PointF[] octagono = new PointF[8];
            for (int i = 0; i < 8; i++) octagono[i] = Polar(new PointF(324, 201), 22.5 + i * 45, 15);
            using (SolidBrush b = new SolidBrush(Negro)) g.FillPolygon(b, octagono);
            float jx = 324 + (e.StickX - 32) * 6 / 32f, jy = 201 - (e.StickY - 32) * 6 / 32f;
            Tema.Circulo(g, jx, jy, 8, Color.FromArgb(62, 58, 66));
            Tema.Circulo(g, jx - 2, jy - 2, 3, Color.FromArgb(120, 116, 126));

            // barra de rasgueo
            Tema.Redonda(g, new RectangleF(178, 233, 96, 31), 15.5f, Negro);
            float dy = e.Arriba ? -7 : e.Abajo ? 7 : 0;
            RectangleF barra = new RectangleF(191, 241.5f + dy, 70, 14);
            if (e.Arriba || e.Abajo) Tema.Redonda(g, RectangleF.Inflate(barra, 5, 5), 12, Color.FromArgb(150, Tema.Marca));
            Tema.Redonda(g, barra, 7, e.Arriba || e.Abajo ? Color.White : Color.FromArgb(56, 52, 60));
            using (Pen p = new Pen(e.Arriba || e.Abajo ? Color.FromArgb(150, 150, 160) : Color.FromArgb(104, 100, 110), 1.2f))
                for (int i = -1; i <= 1; i++) g.DrawLine(p, 199, barra.Y + 7 + i * 3.5f, 253, barra.Y + 7 + i * 3.5f);
            using (SolidBrush b = new SolidBrush(e.Arriba ? Tema.Marca : Color.FromArgb(70, 0, 0, 0)))
                g.FillPolygon(b, new PointF[] { new PointF(226, 221), new PointF(236, 230), new PointF(216, 230) });
            using (SolidBrush b = new SolidBrush(e.Abajo ? Tema.Marca : Color.FromArgb(70, 0, 0, 0)))
                g.FillPolygon(b, new PointF[] { new PointF(226, 277), new PointF(236, 268), new PointF(216, 268) });

            // + y −
            Linea(g, new PointF(134, 259), new PointF(108, 277), Negro, 31);
            BotonRedondo(g, 134, 259, "+", e.Mas, Color.White);
            BotonRedondo(g, 108, 277, "−", estrella, Tema.Cian);

            // palanca de whammy: gira desde su base y marca su recorrido
            PointF eje = new PointF(141, 308);
            const float reposo = -17, recorrido = 40;
            float giro = reposo + recorrido * whammy / 100f;
            RectangleF arco = new RectangleF(eje.X - 88, eje.Y - 88, 176, 176);
            using (Pen p = new Pen(Color.FromArgb(46, 0, 0, 0), 6)) { p.StartCap = p.EndCap = LineCap.Round; g.DrawArc(p, arco, reposo, recorrido); }
            if (whammy > 1)
            {
                using (Pen p = new Pen(Tema.Marca, 6)) { p.StartCap = p.EndCap = LineCap.Round; g.DrawArc(p, arco, reposo, giro - reposo); }
                for (int k = 1; k <= 3; k++) // estela
                    Linea(g, eje, Polar(eje, giro - (giro - reposo) * k / 4f, 80), Color.FromArgb(70 - k * 18, Tema.Marca), 6);
            }
            Tema.Redonda(g, new RectangleF(121, 298, 40, 21), 7, Negro);
            PointF codo = Polar(eje, giro, 58), punta = Polar(eje, giro, 82);
            Linea(g, new PointF(eje.X + 3, eje.Y + 5), new PointF(punta.X + 3, punta.Y + 5), Color.FromArgb(80, 0, 0, 0), 8);
            Linea(g, eje, codo, Color.FromArgb(124, 126, 138), 7.5f);
            Linea(g, new PointF(eje.X, eje.Y - 1.5f), new PointF(codo.X, codo.Y - 1.5f), Color.FromArgb(232, 234, 242), 2.5f);
            Linea(g, codo, punta, Negro, 12);
            Tema.Circulo(g, punta.X, punta.Y, 4, whammy > 1 ? Tema.RojoClaro : Plata);
            Tema.Circulo(g, eje.X, eje.Y, 7.5f, Plata);
            Tema.Circulo(g, eje.X, eje.Y, 3, Negro);

            g.Restore(antes);
        }

        static void BotonRedondo(Graphics g, float x, float y, string signo, bool activo, Color c)
        {
            if (activo) { Tema.Circulo(g, x, y, 19, Color.FromArgb(90, c)); Tema.Circulo(g, x, y, 15, Color.FromArgb(140, c)); }
            Tema.Circulo(g, x, y, 11.5f, activo ? c : Color.FromArgb(48, 44, 52));
            Tema.Aro(g, x, y, 11.5f, activo ? Color.White : Color.FromArgb(96, 92, 102), 1.5f);
            Tema.Escribir(g, signo, 17, true, activo ? Negro : Color.White, new RectangleF(x - 14, y - 15, 28, 28), StringAlignment.Center);
        }

        // ================== Batería de Guitar Hero World Tour ==================
        static void Tubo(Graphics g, float x1, float y1, float x2, float y2, float grosor)
        {
            Linea(g, new PointF(x1, y1), new PointF(x2, y2), Color.FromArgb(46, 43, 50), grosor);
            Linea(g, new PointF(x1 - grosor * 0.2f, y1 - 1), new PointF(x2 - grosor * 0.2f, y2 - 1), Color.FromArgb(94, 90, 102), grosor * 0.18f);
        }

        static void Elipse(Graphics g, float x, float y, float rx, float ry, Color c)
        {
            using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, x - rx, y - ry, rx * 2, ry * 2);
        }

        static void AroElipse(Graphics g, float x, float y, float rx, float ry, Color c, float grosor)
        {
            using (Pen p = new Pen(c, grosor)) g.DrawEllipse(p, x - rx, y - ry, rx * 2, ry * 2);
        }

        // parche: disco negro de malla con el aro de color
        static void Parche(Graphics g, float x, float y, Color c, bool golpe, string etiqueta)
        {
            const float rx = 104, ry = 50;
            if (golpe)
                for (int k = 4; k >= 1; k--) Elipse(g, x, y + 8, rx + k * 8, ry + k * 7, Color.FromArgb(32, c));
            float baja = golpe ? 4 : 0;
            Elipse(g, x + 6, y + 23, rx, ry, Color.FromArgb(120, 0, 0, 0));
            Elipse(g, x, y + 15, rx, ry, Negro);
            using (SolidBrush b = new SolidBrush(Negro)) g.FillRectangle(b, x - rx, y + baja, rx * 2, 15 - baja);
            y += baja;
            Elipse(g, x, y, rx, ry, golpe ? c : Mezcla(Negro, c, 0.72f));
            Elipse(g, x, y - 1, rx - 11, ry - 8, golpe ? Mezcla(c, Color.White, 0.35f) : Color.FromArgb(34, 31, 37));
            if (!golpe)
            {
                AroElipse(g, x, y - 1, rx - 30, ry - 20, Color.FromArgb(50, 46, 55), 1.5f);
                Elipse(g, x - 26, y - 15, 34, 10, Color.FromArgb(16, 255, 255, 255));
            }
            AroElipse(g, x, y, rx, ry, golpe ? Color.White : Color.FromArgb(120, c), 1.5f);
            Tema.Titulo(g, etiqueta, 19, golpe ? Negro : Color.White, new RectangleF(x - rx, y - 16, rx * 2, 30), StringAlignment.Center, 0);
        }

        // platillo: negro acanalado con la perilla de color; se bambolea al golpearlo
        static void Platillo(Graphics g, float x, float y, Color c, bool golpe, string etiqueta, float lado)
        {
            const float rx = 102, ry = 33;
            GraphicsState antes = g.Save();
            g.TranslateTransform(x, y);
            g.RotateTransform(lado * 2 + (lado < 0 ? GiroAmarillo : GiroNaranja) + (golpe ? lado * 5 : 0));
            if (golpe)
                for (int k = 4; k >= 1; k--) Elipse(g, 0, 0, rx + k * 9, ry + k * 6, Color.FromArgb(32, c));
            Elipse(g, 0, 7, rx, ry, Negro);
            Elipse(g, 0, 0, rx, ry, golpe ? c : Color.FromArgb(36, 33, 40));
            for (float f = 0.82f; f > 0.3f; f -= 0.17f)
                AroElipse(g, 0, 0, rx * f, ry * f, Color.FromArgb(golpe ? 120 : 60, Color.White), 1);
            AroElipse(g, 0, 0, rx, ry, golpe ? Color.White : c, 2.5f);
            Elipse(g, 0, -5, 20, 9, Mezcla(Negro, c, 0.55f));
            Elipse(g, 0, -9, 13, 7, c);
            Tema.Titulo(g, etiqueta, 15, golpe ? Negro : Color.White, new RectangleF(-rx, 5, rx * 2, 24), StringAlignment.Center, 0);
            g.Restore(antes);
        }

        // balanceo extra de los platillos tras un golpe, en grados
        public static float GiroAmarillo, GiroNaranja;

        // etiquetas: verde, rojo, amarillo, azul, naranja, pedal
        public static void Bateria(Graphics g, Estado e, string[] etiquetas, int jugador)
        {
            // soporte
            Elipse(g, 520, 424, 250, 12, Color.FromArgb(110, 0, 0, 0));
            Tubo(g, 486, 318, 404, 422, 17);
            Tubo(g, 554, 318, 636, 422, 17);
            Tubo(g, 380, 422, 440, 422, 12);
            Tubo(g, 600, 422, 660, 422, 12);
            Tubo(g, 296, 322, 744, 322, 15);
            Tubo(g, 405, 322, 338, 156, 10);
            Tubo(g, 635, 322, 702, 156, 10);

            Platillo(g, 336, 148, Tema.Trastes[2], e.Brilla(2, e.Amarillo), etiquetas[2], -1);
            Platillo(g, 704, 148, Tema.Trastes[4], e.Brilla(4, e.Naranja), etiquetas[4], 1);
            Parche(g, 292, 286, Tema.Trastes[1], e.Brilla(1, e.Rojo), etiquetas[1]);
            Parche(g, 748, 286, Tema.Trastes[0], e.Brilla(0, e.Verde), etiquetas[0]);
            Parche(g, 520, 232, Tema.Trastes[3], e.Brilla(3, e.Azul), etiquetas[3]);

            // módulo central: control con luces, joystick y + / −
            Tema.Forma(g, Tema.Cortada(new RectangleF(432, 314, 176, 70), 16), Negro, 6);
            Tema.Redonda(g, new RectangleF(468, 322, 104, 22), 5, Color.FromArgb(230, 231, 236));
            for (int i = 0; i < 4; i++)
                Tema.Circulo(g, 490 + i * 20, 333, 4, e.Conectado && i == jugador ? Jugador : Color.FromArgb(150, 152, 160));
            BotonRedondo(g, 460, 364, "−", e.Menos, Tema.Cian);
            BotonRedondo(g, 580, 364, "+", e.Mas, Color.White);
            Tema.Circulo(g, 520, 364, 15, Negro2);
            Tema.Circulo(g, 520 + (e.StickX - 32) * 7 / 32f, 364 - (e.StickY - 32) * 7 / 32f, 8, Plata);

            // pedal del bombo
            bool pedal = e.Brilla(5, e.Pedal);
            Color morado = Color.FromArgb(176, 96, 255);
            if (pedal) Elipse(g, 882, 400, 82, 40, Color.FromArgb(70, morado));
            Tema.Forma(g, Tema.Para(new RectangleF(826, 408, 122, 16), 12), Negro2, 4);
            float alto = pedal ? 404 : 386;
            using (SolidBrush b = new SolidBrush(pedal ? morado : Color.FromArgb(52, 48, 58)))
                g.FillPolygon(b, new PointF[] { new PointF(840, 410), new PointF(930, alto), new PointF(946, alto + 8), new PointF(856, 420) });
            using (Pen p = new Pen(morado, 2))
                g.DrawLine(p, 930, alto, 946, alto + 8);
            Tema.Titulo(g, "Pedal " + etiquetas[5], 13, pedal ? morado : Tema.Gris, new RectangleF(812, 350, 160, 22), StringAlignment.Center, 2);
        }
    }
}
