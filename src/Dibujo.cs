using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace UniversalPlasticGuitar
{
    // Los instrumentos en vivo. Las dos guitarras están trazadas sobre fotos de frente de las reales:
    // la Les Paul de Guitar Hero III para Wii y la de 6 trastes de Guitar Hero Live.
    static class Dibujo
    {
        static Color Mezcla(Color a, Color b, float t) { return Tema.Mezcla(a, b, t); }
        static Color Gris(int v) { return Color.FromArgb(v, v, Math.Min(255, v + 5)); }

        static readonly Color Oro = Color.FromArgb(214, 176, 96);
        static readonly Color Crema = Color.FromArgb(232, 226, 210);

        // ---------- materiales ----------
        // luz tenue detrás del instrumento
        public static void Foco(Graphics g, RectangleF r)
        {
            RectangleF e = new RectangleF(r.X + r.Width * 0.04f, r.Y + r.Height * 0.08f, r.Width * 0.92f, r.Height * 0.86f);
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(e);
                using (PathGradientBrush b = new PathGradientBrush(p))
                {
                    b.CenterColor = Color.FromArgb(88, 200, 16, 46);
                    b.SurroundColors = new Color[] { Color.FromArgb(0, 109, 0, 18) };
                    g.FillPath(b, p);
                }
            }
        }

        static void Sombra(Graphics g, GraphicsPath p, float dx, float dy)
        {
            using (GraphicsPath s = (GraphicsPath)p.Clone())
            using (Matrix m = new Matrix())
            {
                m.Translate(dx, dy);
                s.Transform(m);
                for (int i = 4; i >= 1; i--)
                    using (Pen pen = new Pen(Color.FromArgb(17, 0, 0, 0), i * 9)) { pen.LineJoin = LineJoin.Round; g.DrawPath(pen, s); }
                using (SolidBrush b = new SolidBrush(Color.FromArgb(90, 0, 0, 0))) g.FillPath(b, s);
            }
        }

        static void Pieza(Graphics g, GraphicsPath p, Color arriba, Color abajo)
        {
            RectangleF r = p.GetBounds();
            r.Inflate(1, 1);
            using (LinearGradientBrush b = new LinearGradientBrush(r, arriba, abajo, 90f)) g.FillPath(b, p);
        }

        static void Placa(Graphics g, RectangleF r, float radio, Color arriba, Color abajo)
        {
            using (GraphicsPath p = Tema.Redondo(r, radio)) Pieza(g, p, arriba, abajo);
        }

        static void Filo(Graphics g, GraphicsPath p, Color c, float grosor)
        {
            using (Pen pen = new Pen(c, grosor)) { pen.LineJoin = LineJoin.Round; g.DrawPath(pen, p); }
        }

        static void Esfera(Graphics g, float x, float y, float radio, Color luz, Color borde)
        {
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(x - radio, y - radio, radio * 2, radio * 2);
                using (PathGradientBrush b = new PathGradientBrush(p))
                {
                    b.CenterPoint = new PointF(x - radio * 0.3f, y - radio * 0.35f);
                    b.CenterColor = luz;
                    b.SurroundColors = new Color[] { borde };
                    g.FillPath(b, p);
                }
            }
        }

        static void Linea(Graphics g, PointF a, PointF b, Color c, float grosor)
        {
            using (Pen p = new Pen(c, grosor)) { p.StartCap = p.EndCap = LineCap.Round; g.DrawLine(p, a, b); }
        }

        static PointF Polar(PointF centro, double grados, float largo)
        {
            double a = grados * Math.PI / 180;
            return new PointF(centro.X + (float)Math.Cos(a) * largo, centro.Y + (float)Math.Sin(a) * largo);
        }

        static void Aura(Graphics g, GraphicsPath p, Color c)
        {
            for (int k = 4; k >= 1; k--)
                using (Pen pen = new Pen(Color.FromArgb(46, c), k * 9)) { pen.LineJoin = LineJoin.Round; g.DrawPath(pen, p); }
        }

        static PointF[] Puntos(params float[] v)
        {
            PointF[] r = new PointF[v.Length / 2];
            for (int i = 0; i < r.Length; i++) r[i] = new PointF(v[i * 2], v[i * 2 + 1]);
            return r;
        }

        // ============================ Contornos =============================
        // Coordenadas propias de cada guitarra, con el clavijero a la derecha

        static readonly PointF[] BordeWii = Puntos(
            90, 85, 130, 52, 200, 35, 280, 38, 350, 60, 400, 95, 445, 132, 492, 156, 540, 161, 590, 147,
            640, 124, 672, 128, 697, 162, 708, 205, 706, 262, 690, 318, 642, 343, 612, 364, 601, 392, 607, 422,
            628, 446, 643, 462, 626, 471, 590, 462, 545, 444, 500, 426, 455, 429, 420, 456, 380, 486, 330, 506,
            270, 513, 200, 505, 140, 481, 90, 441, 50, 391, 30, 331, 22, 270, 25, 201, 40, 141, 62, 108);

        static readonly PointF[] BordeLive = Puntos(
            705, 184, 672, 175, 648, 160, 647, 137, 668, 112, 708, 93, 752, 84, 771, 74, 762, 59, 722, 48,
            648, 39, 575, 45, 505, 55, 435, 46, 355, 20, 268, 6, 200, 7, 150, 20, 113, 52, 90, 100,
            75, 162, 70, 225, 74, 285, 85, 372, 107, 427, 142, 455, 200, 466, 270, 462, 332, 448, 382, 420,
            432, 402, 492, 400, 552, 416, 602, 431, 645, 441, 673, 431, 683, 417, 668, 405, 636, 398, 596, 383,
            567, 360, 563, 335, 580, 313, 612, 301, 660, 296, 705, 292, 712, 238);

        static readonly PointF[] PalaWii = Puntos(
            1358, 237, 1375, 249, 1395, 227, 1415, 221, 1461, 230, 1501, 234, 1540, 233, 1574, 227, 1578, 258,
            1579, 270, 1590, 282, 1592, 292, 1590, 305, 1585, 318, 1582, 340, 1585, 368, 1570, 371, 1539, 365,
            1492, 359, 1461, 359, 1426, 366, 1408, 367, 1391, 343, 1370, 332, 1358, 337);

        static readonly PointF[] PalaLive = Puntos(
            1308, 209, 1332, 202, 1350, 170, 1368, 172, 1422, 188, 1462, 198, 1528, 196, 1540, 205, 1576, 308,
            1572, 319, 1522, 306, 1452, 300, 1402, 309, 1368, 326, 1355, 323, 1348, 300, 1322, 282, 1308, 280);

        public static GraphicsPath Cuerpo(bool live)
        {
            GraphicsPath p = new GraphicsPath();
            p.AddClosedCurve(live ? BordeLive : BordeWii, 0.4f);
            return p;
        }

        static readonly float[] ColumnaWii = { 1324, 1269, 1215, 1164, 1112 }; // verde ... naranja
        static readonly float[] ColumnaLive = { 1280, 1228, 1176 };            // columnas 1, 2 y 3

        public static PointF CentroTraste(bool live, int i)
        {
            if (!live) return new PointF(ColumnaWii[i], 287);
            return new PointF(ColumnaLive[i % 3], i < 3 ? 224 : 265);
        }

        public static PointF CentroRasgueo(bool live) { return live ? new PointF(426, 241) : new PointF(381, 288); }

        // ============================ Colocación ============================
        // la guitarra gira como la real y se acomoda para no salirse del área
        static void Colocar(Graphics g, bool live, RectangleF area, float angulo)
        {
            using (GraphicsPath contorno = Cuerpo(live))
            {
                contorno.AddPolygon(live ? PalaLive : PalaWii);
                RectangleF quieta = contorno.GetBounds();
                float tope = Math.Min(area.Width / quieta.Width, area.Height / quieta.Height);
                using (Matrix giro = new Matrix())
                {
                    giro.Rotate(-angulo);
                    using (GraphicsPath girada = (GraphicsPath)contorno.Clone())
                    {
                        girada.Flatten(giro, 1);
                        RectangleF r = girada.GetBounds();
                        r.Inflate(14, 14);
                        float s = Math.Min(tope, Math.Min(area.Width / r.Width, area.Height / r.Height));
                        g.TranslateTransform(area.X + area.Width / 2, area.Y + area.Height / 2);
                        g.ScaleTransform(s, s);
                        g.TranslateTransform(-(r.X + r.Width / 2), -(r.Y + r.Height / 2));
                        g.RotateTransform(-angulo);
                    }
                }
            }
        }

        // whammy: 0..100 ya suavizado; angulo: grados que está levantado el mástil
        public static void Guitarra(Graphics g, Estado e, float whammy, RectangleF area, float angulo,
                                    float[] notas, float rasgueo, float tiempo)
        {
            bool live = e.Tipo == Instrumento.GuitarraLive;
            bool estrella = e.Menos || e.Inclinada;
            GraphicsState antes = g.Save();
            Colocar(g, live, area, angulo);
            if (live) Live(g, e, whammy, estrella); else Wii(g, e, whammy, estrella);
            if (notas != null) Efectos.Guitarra(g, notas, rasgueo, live);
            if (estrella && tiempo >= 0) Efectos.StarPower(g, tiempo, live);
            g.Restore(antes);
        }

        // la guitarra de Wii sin pulsaciones, para dibujos pequeños; el centro queda en (810, 275)
        public static void Silueta(Graphics g)
        {
            Estado e = new Estado();
            e.Tipo = Instrumento.Guitarra;
            Wii(g, e, 0, false);
        }

        static void Resplandor(Graphics g, GraphicsPath p)
        {
            for (int i = 5; i >= 1; i--)
                using (Pen pen = new Pen(Color.FromArgb(34, Tema.Cian), i * 15)) { pen.LineJoin = LineJoin.Round; g.DrawPath(pen, p); }
        }

        // ====================== Les Paul de Wii ======================
        static void Wii(Graphics g, Estado e, float whammy, bool estrella)
        {
            Color negro = Color.FromArgb(17, 17, 19), orilla = Color.FromArgb(92, 96, 106);

            using (GraphicsPath cuerpo = Cuerpo(false))
            {
                using (GraphicsPath canto = (GraphicsPath)cuerpo.Clone()) // el grosor de la caja, en negro
                using (Matrix m = new Matrix())
                {
                    m.Translate(7, 17);
                    canto.Transform(m);
                    Sombra(g, canto, 6, 20);
                    if (estrella) Resplandor(g, canto);
                    using (SolidBrush b = new SolidBrush(negro)) g.FillPath(b, canto);
                    Filo(g, canto, orilla, 2.5f);
                }
                using (Pen p = new Pen(negro, 17)) { p.LineJoin = LineJoin.Round; g.DrawPath(p, cuerpo); }
                RectangleF r = cuerpo.GetBounds();
                using (LinearGradientBrush b = new LinearGradientBrush(r, Color.FromArgb(255, 255, 253), Color.FromArgb(212, 212, 216), 65f))
                    g.FillPath(b, cuerpo);
                Filo(g, cuerpo, estrella ? Tema.Cian : Color.FromArgb(150, 255, 255, 255), estrella ? 7 : 2);
            }

            // mástil
            RectangleF mastil = new RectangleF(586, 236, 780, 102);
            Placa(g, new RectangleF(590, 250, 760, 104), 6, Color.FromArgb(60, 0, 0, 0), Color.FromArgb(60, 0, 0, 0));
            Placa(g, mastil, 5, Gris(44), Gris(13));
            for (float x = 622; x < 1070; x += 41)
            {
                Linea(g, new PointF(x, 241), new PointF(x, 333), Gris(8), 4);
                Linea(g, new PointF(x + 3, 241), new PointF(x + 3, 333), Gris(52), 1.5f);
            }
            Tema.Contorno(g, mastil, 5, orilla, 2);

            // clavijero
            using (GraphicsPath pala = new GraphicsPath())
            {
                pala.AddPolygon(PalaWii);
                Sombra(g, pala, 6, 18);
                Pieza(g, pala, Gris(40), Gris(12));
                Filo(g, pala, orilla, 2.5f);
            }
            foreach (PointF c in Puntos(1447, 256, 1495, 257, 1542, 259, 1452, 332, 1500, 334, 1547, 335))
            {
                Esfera(g, c.X, c.Y, 14, Gris(84), Gris(10));
                Esfera(g, c.X - 1, c.Y - 1, 7, Gris(120), Gris(26));
            }

            // trastes: piezas en U con el filo de color
            bool[] activos = { e.Verde, e.Rojo, e.Amarillo, e.Azul, e.Naranja };
            for (int i = 0; i < 5; i++)
            {
                float x = ColumnaWii[i] - 22;
                Color c = Tema.Trastes[i];
                using (GraphicsPath u = new GraphicsPath())
                {
                    u.AddArc(x, 257, 12, 12, 180, 90);
                    u.AddArc(x + 32, 257, 12, 12, 270, 90);
                    u.AddArc(x, 276, 44, 42, 0, 180);
                    u.CloseFigure();
                    if (activos[i])
                    {
                        Aura(g, u, c);
                        Pieza(g, u, Mezcla(c, Color.White, 0.55f), c);
                        Filo(g, u, Color.White, 5);
                    }
                    else
                    {
                        Pieza(g, u, Gris(34), Gris(6));
                        Filo(g, u, c, 6.5f);
                    }
                }
            }

            // hueco de la caja (ahí se mete el control, que no se dibuja)
            Placa(g, new RectangleF(105, 147, 320, 76), 12, Gris(176), Gris(236));
            Placa(g, new RectangleF(109, 151, 312, 68), 9, Gris(5), Gris(26));

            // joystick
            PointF[] octagono = new PointF[8];
            for (int i = 0; i < 8; i++) octagono[i] = Polar(new PointF(621, 179), 22.5 + i * 45, 35);
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddPolygon(octagono);
                Sombra(g, p, 3, 7);
                Pieza(g, p, Gris(50), Gris(8));
            }
            float jx = 621 + (e.StickX - 32) * 13 / 32f, jy = 179 - (e.StickY - 32) * 13 / 32f;
            Esfera(g, jx, jy, 21, Gris(118), Gris(14));

            // barra de rasgueo
            RectangleF ranura = new RectangleF(274, 256, 215, 64);
            bool movida = e.Arriba || e.Abajo;
            if (movida) Tema.Redonda(g, RectangleF.Inflate(ranura, 12, 12), 44, Color.FromArgb(120, Tema.Marca));
            Placa(g, ranura, 32, Gris(40), Gris(8));
            Placa(g, new RectangleF(292, 266, 180, 44), 22, Gris(3), Gris(24));
            float dy = e.Arriba ? -11 : e.Abajo ? 11 : 0;
            Placa(g, new RectangleF(303, 272 + dy, 158, 32), 7, movida ? Color.White : Gris(92), movida ? Gris(190) : Gris(30));
            for (int i = 0; i < 2; i++)
                Linea(g, new PointF(312, 283 + dy + i * 11), new PointF(452, 283 + dy + i * 11), movida ? Gris(120) : Gris(10), 4);

            // botones + y −, en su pieza doble
            using (Pen p = new Pen(negro, 56)) { p.StartCap = p.EndCap = LineCap.Round; g.DrawLine(p, 154, 321, 101, 355); }
            Tema.Circulo(g, 154, 321, 35, negro);
            Tema.Circulo(g, 101, 355, 36, negro);
            Redondo(g, 154, 321, 23, "+", e.Mas, Color.White);
            Redondo(g, 101, 355, 24, "−", estrella, Tema.Cian);

            // whammy: varilla metálica con punta negra, gira desde su base
            Placa(g, new RectangleF(136, 396, 84, 50), 11, Gris(36), Gris(6));
            Varilla(g, new PointF(166, 421), -13.5f, 32, whammy, 140, 190, 9, 22);
        }

        static void Redondo(Graphics g, float x, float y, float radio, string signo, bool activo, Color c)
        {
            if (activo) { Tema.Circulo(g, x, y, radio + 18, Color.FromArgb(80, c)); Tema.Circulo(g, x, y, radio + 8, Color.FromArgb(140, c)); }
            Esfera(g, x, y, radio, activo ? Color.White : Gris(112), activo ? c : Gris(16));
            Tema.Escribir(g, signo, radio * 1.3f, true, activo ? Gris(12) : Color.White,
                          new RectangleF(x - radio, y - radio - 1, radio * 2, radio * 2), StringAlignment.Center);
        }

        static void Varilla(Graphics g, PointF eje, float reposo, float recorrido, float whammy, float metal, float largo, float grueso, float punta)
        {
            float giro = reposo + recorrido * whammy / 100f;
            if (whammy > 1)
                using (Pen p = new Pen(Tema.Marca, 9))
                {
                    p.StartCap = p.EndCap = LineCap.Round;
                    float r = largo + 20;
                    g.DrawArc(p, new RectangleF(eje.X - r, eje.Y - r, r * 2, r * 2), reposo, giro - reposo);
                }
            PointF codo = Polar(eje, giro, metal), fin = Polar(eje, giro, largo);
            Linea(g, new PointF(eje.X + 6, eje.Y + 14), new PointF(fin.X + 6, fin.Y + 14), Color.FromArgb(60, 0, 0, 0), grueso + 3);
            Linea(g, eje, codo, Gris(80), grueso + 2);
            Linea(g, eje, codo, Gris(188), grueso - 2);
            Linea(g, new PointF(eje.X, eje.Y - 2), new PointF(codo.X, codo.Y - 2), Color.White, 2.5f);
            Linea(g, codo, fin, Gris(14), punta);
            Linea(g, new PointF(codo.X, codo.Y - punta * 0.24f), new PointF(fin.X, fin.Y - punta * 0.24f), Color.FromArgb(70, 255, 255, 255), 3);
            Esfera(g, eje.X, eje.Y, grueso, Gris(210), Gris(60));
        }

        // =================== Guitarra de 6 trastes (Live) ===================
        // filete crema por dentro del canto
        static void Filete(Graphics g, GraphicsPath p, Brush fondo, Color c)
        {
            GraphicsState antes = g.Save();
            g.SetClip(p, CombineMode.Intersect);
            Filo(g, p, c, 24);
            using (Pen pen = new Pen(fondo, 16)) { pen.LineJoin = LineJoin.Round; g.DrawPath(pen, p); }
            g.Restore(antes);
        }

        static void Perilla(Graphics g, float x, float y, float radio)
        {
            Tema.Circulo(g, x, y, radio, Gris(74));
            Esfera(g, x, y, radio - 2, Gris(116), Gris(14));
        }

        static void Live(Graphics g, Estado e, float whammy, bool estrella)
        {
            Color orilla = Color.FromArgb(104, 108, 118);
            foreach (PointF c in Puntos(53, 242, 781, 72, 676, 414)) Perilla(g, c.X, c.Y, 15); // sujetadores

            // mástil de madera
            using (GraphicsPath mastil = new GraphicsPath())
            {
                mastil.AddPolygon(Puntos(600, 196, 1312, 208, 1312, 281, 600, 291));
                Sombra(g, mastil, 5, 16);
                Pieza(g, mastil, Color.FromArgb(158, 102, 72), Color.FromArgb(92, 52, 36));
                Filo(g, mastil, Color.FromArgb(200, 190, 176), 3);
            }
            foreach (float x in new float[] { 735, 790, 842, 894, 940, 985, 1030, 1076, 1118 })
            {
                Linea(g, new PointF(x, 200), new PointF(x, 288), Gris(150), 4.5f);
                Linea(g, new PointF(x - 1, 200), new PointF(x - 1, 288), Gris(232), 1.5f);
            }
            foreach (PointF c in Puntos(763, 243, 868, 243, 962, 221, 962, 267, 1053, 243))
                Esfera(g, c.X, c.Y, 7, Color.White, Gris(180));

            // clavijero
            using (GraphicsPath pala = new GraphicsPath())
            using (SolidBrush fondo = new SolidBrush(Color.FromArgb(13, 13, 15)))
            {
                pala.AddPolygon(PalaLive);
                Sombra(g, pala, 6, 18);
                g.FillPath(fondo, pala);
                Filete(g, pala, fondo, Crema);
                Filo(g, pala, orilla, 2.5f);
            }
            foreach (PointF c in Puntos(1380, 206, 1443, 218, 1507, 223, 1390, 278, 1457, 273, 1522, 278)) Perilla(g, c.X, c.Y, 12);
            using (GraphicsPath pua = new GraphicsPath())
            {
                pua.AddClosedCurve(Puntos(1331, 232, 1362, 230, 1370, 240, 1352, 262, 1331, 244), 0.35f);
                Pieza(g, pua, Color.White, Gris(196));
            }

            // caja negra brillante
            using (GraphicsPath cuerpo = Cuerpo(true))
            using (SolidBrush fondo = new SolidBrush(Color.FromArgb(13, 13, 15)))
            {
                Sombra(g, cuerpo, 8, 22);
                if (estrella) Resplandor(g, cuerpo);
                g.FillPath(fondo, cuerpo);
                GraphicsState antes = g.Save();
                g.SetClip(cuerpo, CombineMode.Intersect);
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(0, -10, 820, 190), Color.FromArgb(74, 255, 255, 255), Color.FromArgb(14, 255, 255, 255), 90f))
                    g.FillPolygon(b, Puntos(40, -10, 800, -10, 800, 40, 60, 170));
                g.Restore(antes);
                Filete(g, cuerpo, fondo, estrella ? Tema.Cian : Crema);
                Filo(g, cuerpo, orilla, 2.5f);
            }

            // línea decorativa
            using (Pen p = new Pen(Crema, 3.5f))
            {
                p.LineJoin = LineJoin.Round;
                g.DrawLines(p, Puntos(357, 290, 357, 385, 364, 394, 377, 393, 541, 319, 557, 297));
            }

            // marco dorado del rasgueo
            Color oroClaro = Mezcla(Oro, Color.White, 0.35f), oroOscuro = Mezcla(Oro, Color.Black, 0.3f);
            bool movida = e.Arriba || e.Abajo;
            if (movida) Tema.Redonda(g, new RectangleF(266, 182, 344, 122), 30, Color.FromArgb(110, Tema.Marca));
            Placa(g, new RectangleF(280, 196, 76, 95), 8, oroClaro, oroOscuro);
            Placa(g, new RectangleF(521, 196, 76, 95), 8, oroClaro, oroOscuro);
            Placa(g, new RectangleF(292, 200, 268, 84), 42, oroClaro, oroOscuro);
            Placa(g, new RectangleF(302, 209, 248, 66), 33, Gris(4), Gris(22));
            Tema.Contorno(g, new RectangleF(316, 221, 220, 42), 21, Oro, 3.5f);
            float dy = e.Arriba ? -9 : e.Abajo ? 9 : 0;
            Placa(g, new RectangleF(336, 231 + dy, 184, 21), 6, movida ? Color.White : Gris(128), movida ? Gris(190) : Gris(52));

            // Hero Power (el botón dorado vertical)
            if (estrella) Tema.Redonda(g, new RectangleF(188, 136, 80, 214), 40, Color.FromArgb(110, Tema.Cian));
            Placa(g, new RectangleF(204, 152, 49, 183), 22, oroClaro, oroOscuro);
            Perilla(g, 229, 171, 13);
            Perilla(g, 229, 316, 13);
            Placa(g, new RectangleF(214, 190, 30, 108), 6, estrella ? Color.White : Gris(40), estrella ? Tema.Cian : Gris(10));
            using (SolidBrush b = new SolidBrush(estrella ? Gris(20) : Crema))
                g.FillPolygon(b, Puntos(233, 214, 221, 248, 229, 248, 224, 276, 238, 238, 230, 238));

            // botones redondos: pausa y cruceta
            BotonOro(g, 232, 428, e.Mas);
            Tema.Aro(g, 232, 428, 9, e.Mas ? Gris(10) : Color.White, 4);
            BotonOro(g, 314, 416, false);
            float jx = 314 + (e.StickX - 32) * 9 / 32f, jy = 416 - (e.StickY - 32) * 9 / 32f;
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillPolygon(b, Puntos(jx, jy - 13, jx + 13, jy, jx, jy + 13, jx - 13, jy));
            Tema.Circulo(g, jx, jy, 4, Gris(14));

            // whammy
            Placa(g, new RectangleF(121, 336, 68, 43), 10, Gris(52), Gris(8));
            Varilla(g, new PointF(160, 354), -3, 11, whammy, 198, 284, 8, 19);

            // trastes: tres columnas, arriba los negros y abajo los blancos
            bool[] activos = { e.Verde, e.Rojo, e.Amarillo, e.Azul, e.Naranja, e.Pedal };
            for (int i = 0; i < 6; i++)
            {
                PointF c = CentroTraste(true, i);
                bool negro = i < 3;
                RectangleF r = new RectangleF(c.X - 23, c.Y - 19, 46, 38);
                using (GraphicsPath p = Tema.Redondo(r, 9))
                {
                    if (activos[i]) Aura(g, p, Tema.Marca);
                    else Sombra(g, p, 1, 5);
                    Pieza(g, p, activos[i] ? Tema.RojoClaro : negro ? Gris(76) : Color.White,
                                activos[i] ? Tema.Marca : negro ? Gris(10) : Gris(176));
                    Filo(g, p, activos[i] ? Color.White : negro ? Gris(150) : Gris(110), activos[i] ? 4.5f : 2);
                }
                for (int k = -1; k <= 1; k++) // relieve para distinguirlos al tacto, como los reales
                    Tema.Circulo(g, c.X + k * 10, c.Y + (negro ? -5 : 5), 2.5f, Color.FromArgb(120, negro ? Color.White : Color.Black));
            }
        }

        static void BotonOro(Graphics g, float x, float y, bool activo)
        {
            if (activo) Tema.Circulo(g, x, y, 42, Color.FromArgb(110, Color.White));
            Tema.Circulo(g, x + 2, y + 4, 25, Color.FromArgb(110, 0, 0, 0));
            Esfera(g, x, y, 25, Mezcla(Oro, Color.White, 0.5f), Mezcla(Oro, Color.Black, 0.35f));
            Esfera(g, x, y, 19, activo ? Color.White : Gris(60), activo ? Gris(190) : Gris(8));
        }

        // ============================= Batería ==============================
        // vista desde arriba, como un mapa: dos platillos arriba, tres tambores abajo y el pedal
        static readonly PointF[] Piezas = Puntos(888, 446, 360, 446, 482, 306, 624, 430, 766, 306, 624, 579);
        static readonly Color Morado = Color.FromArgb(160, 92, 232);

        public static string NombrePieza(int i)
        {
            return i == 0 ? L.T("Verde", "Green") : i == 1 ? L.T("Rojo", "Red") : i == 2 ? L.T("Amarillo", "Yellow")
                 : i == 3 ? L.T("Azul", "Blue") : i == 4 ? L.T("Naranja", "Orange") : L.T("Pedal", "Kick");
        }

        public static PointF CentroPieza(int i) { return Piezas[i]; }
        public static float RadioPieza(int i) { return i == 2 || i == 4 ? 72 : i == 5 ? 90 : 84; }
        public static Color ColorPieza(int i) { return i < 5 ? Tema.Trastes[i] : Morado; }

        // etiquetas: verde, rojo, amarillo, azul, naranja, pedal; notas: destello de cada golpe o -1
        public static void Bateria(Graphics g, Estado e, string[] etiquetas, float[] notas)
        {
            bool[] golpes =
            {
                e.Brilla(0, e.Verde), e.Brilla(1, e.Rojo), e.Brilla(2, e.Amarillo),
                e.Brilla(3, e.Azul), e.Brilla(4, e.Naranja), e.Brilla(5, e.Pedal)
            };
            for (int i = 0; i < 5; i++)
            {
                PointF c = Piezas[i];
                bool platillo = i == 2 || i == 4, si = golpes[i];
                float r = RadioPieza(i);
                float bote = notas != null && notas[i] >= 0 ? (float)Math.Sin(Math.Min(1, notas[i] * 2.2f) * Math.PI) * 0.06f : 0;
                r *= 1 - bote;
                Color color = Tema.Trastes[i];
                if (si) Tema.Circulo(g, c.X, c.Y, r + 14, Color.FromArgb(70, color));
                Tema.Circulo(g, c.X, c.Y + 7, r + 2, Color.FromArgb(110, 0, 0, 0));
                if (platillo)
                {
                    Esfera(g, c.X, c.Y, r, Mezcla(color, Color.White, si ? 0.75f : 0.3f), Mezcla(color, Color.Black, si ? 0 : 0.34f));
                    for (float f = 0.86f; f > 0.5f; f -= 0.12f) Tema.Aro(g, c.X, c.Y, r * f, Color.FromArgb(40, 0, 0, 0), 1.2f);
                    Tema.Aro(g, c.X, c.Y, r, Mezcla(color, Color.White, 0.55f), 2);
                }
                else
                {
                    Esfera(g, c.X, c.Y, r, Gris(228), Gris(104));
                    Tema.Circulo(g, c.X, c.Y, r - 6, si ? Mezcla(color, Color.White, 0.25f) : color);
                    Esfera(g, c.X, c.Y, r - 18, si ? Color.White : Gris(60), si ? color : Gris(18));
                }
                Tecla(g, etiquetas[i], c.X, c.Y - 12);
            }

            // pedal del bombo: una barra ancha abajo, como en la pantalla del juego
            bool pedal = golpes[5];
            RectangleF barra = new RectangleF(Piezas[5].X - 190, Piezas[5].Y - 26 + (pedal ? 4 : 0), 380, 52);
            if (pedal) Tema.Redonda(g, RectangleF.Inflate(barra, 12, 12), 36, Color.FromArgb(80, Morado));
            Tema.Redonda(g, new RectangleF(barra.X, barra.Y + 7, barra.Width, barra.Height), 26, Color.FromArgb(110, 0, 0, 0));
            Placa(g, barra, 26, Mezcla(Morado, Color.White, pedal ? 0.65f : 0.2f), Mezcla(Morado, Color.Black, pedal ? 0 : 0.4f));
            Tema.Contorno(g, barra, 26, Mezcla(Morado, Color.White, 0.55f), 2);
            Iconos.Dibujar(g, "Pedal", barra.X + (etiquetas[5].Length > 0 ? 130 : 190), barra.Y + 26, 34, pedal ? Gris(14) : Color.White);
            Tecla(g, etiquetas[5], barra.X + 244, barra.Y + 14);

            // joystick del control, para los menús: la perilla se mueve con el real
            float jx = (e.StickX - 32) / 32f, jy = (32 - e.StickY) / 32f;
            bool movido = Math.Abs(jx) >= 0.5f || Math.Abs(jy) >= 0.5f;
            Tema.Circulo(g, 624, 270, 36, Tema.Control);
            Tema.Aro(g, 624, 270, 36, movido ? Color.White : Tema.Linea, 1.5f);
            Tema.Circulo(g, 624 + jx * 19, 270 + jy * 19, 16, movido ? Tema.Cian : Tema.Gris);

            Extra(g, 316, 579, "−", "Estrella", e.Menos, Tema.Cian);
            Extra(g, 932, 579, "+", "Pausa", e.Mas, Color.White);
        }

        static void Tecla(Graphics g, string s, float x, float y)
        {
            if (s.Length == 0) return;
            float w = Math.Max(30, 14 + s.Length * 9);
            Tema.Redonda(g, new RectangleF(x - w / 2, y, w, 24), 6, Color.FromArgb(225, 11, 9, 10));
            Tema.Titulo(g, s, 13, Color.White, new RectangleF(x - 50, y, 100, 23), StringAlignment.Center);
        }

        static void Extra(Graphics g, float x, float y, string boton, string icono, bool activo, Color c)
        {
            RectangleF r = new RectangleF(x - 46, y - 18, 92, 36);
            Tema.Redonda(g, r, 18, activo ? c : Tema.Control);
            Tema.Contorno(g, r, 18, activo ? Color.White : Tema.Linea, 1);
            Color tinta = activo ? Gris(14) : Tema.Gris;
            Tema.Titulo(g, boton, 22, tinta, new RectangleF(x - 38, y - 19, 36, 36), StringAlignment.Center);
            Iconos.Dibujar(g, icono, x + 16, y, 22, tinta);
        }
    }
}
