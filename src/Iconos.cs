using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;

namespace UniversalPlasticGuitar
{
    // Dibuja los iconos de la libreria (ver IconosTrazos.cs) a cualquier tamano y color
    static partial class Iconos
    {
        static readonly Dictionary<string, GraphicsPath> formas = new Dictionary<string, GraphicsPath>();

        // centrado en (x, y); tam es el lado del cuadro
        public static void Dibujar(Graphics g, string nombre, float x, float y, float tam, Color color)
        {
            GraphicsPath p = Forma(nombre);
            GraphicsState antes = g.Save();
            g.TranslateTransform(x - tam / 2, y - tam / 2);
            g.ScaleTransform(tam / 24, tam / 24);
            using (SolidBrush b = new SolidBrush(color)) g.FillPath(b, p);
            g.Restore(antes);
        }

        // la figura, ajustada a un lienzo de 24 x 24
        static GraphicsPath Forma(string nombre)
        {
            GraphicsPath p;
            if (formas.TryGetValue(nombre, out p)) return p;
            string[] t = Trazos[nombre];
            p = new Lector(t[1]).Leer();
            float lado = float.Parse(t[0], CultureInfo.InvariantCulture);
            if (lado != 24)
                using (Matrix m = new Matrix())
                {
                    m.Scale(24 / lado, 24 / lado);
                    p.Transform(m);
                }
            formas[nombre] = p;
            return p;
        }

        // lector del atributo "d" de un trazo SVG
        class Lector
        {
            readonly string d;
            int i;
            readonly GraphicsPath p = new GraphicsPath(FillMode.Winding);
            PointF aqui, inicio, control;
            char anterior;

            public Lector(string trazo) { d = trazo; }

            void Saltar() { while (i < d.Length && (d[i] == ' ' || d[i] == ',' || d[i] == '\n' || d[i] == '\r' || d[i] == '\t')) i++; }

            bool HayNumero()
            {
                Saltar();
                return i < d.Length && (char.IsDigit(d[i]) || d[i] == '-' || d[i] == '+' || d[i] == '.');
            }

            float Numero()
            {
                Saltar();
                int desde = i;
                if (d[i] == '-' || d[i] == '+') i++;
                bool punto = false;
                while (i < d.Length && (char.IsDigit(d[i]) || d[i] == '.' && !punto))
                {
                    if (d[i] == '.') punto = true;
                    i++;
                }
                if (i < d.Length && (d[i] == 'e' || d[i] == 'E'))
                {
                    i += 2;
                    while (i < d.Length && char.IsDigit(d[i])) i++;
                }
                return float.Parse(d.Substring(desde, i - desde), CultureInfo.InvariantCulture);
            }

            // las banderas de un arco pueden venir pegadas ("011 1")
            bool Bandera()
            {
                Saltar();
                return d[i++] == '1';
            }

            PointF Punto(bool relativo)
            {
                float x = Numero(), y = Numero();
                return relativo ? new PointF(aqui.X + x, aqui.Y + y) : new PointF(x, y);
            }

            public GraphicsPath Leer()
            {
                char orden = 'M';
                while (true)
                {
                    Saltar();
                    if (i >= d.Length) return p;
                    if (char.IsLetter(d[i])) orden = d[i++];
                    else if (orden == 'M') orden = 'L';
                    else if (orden == 'm') orden = 'l';
                    bool rel = char.IsLower(orden);
                    char o = char.ToUpperInvariant(orden);
                    if (o == 'Z') { p.CloseFigure(); aqui = inicio; }
                    else if (o == 'M') { aqui = inicio = Punto(rel); p.StartFigure(); }
                    else if (o == 'L') Linea(Punto(rel));
                    else if (o == 'H') { float x = Numero(); Linea(new PointF(rel ? aqui.X + x : x, aqui.Y)); }
                    else if (o == 'V') { float y = Numero(); Linea(new PointF(aqui.X, rel ? aqui.Y + y : y)); }
                    else if (o == 'C') { PointF a = Punto(rel), b = Punto(rel), c = Punto(rel); Curva(a, b, c); }
                    else if (o == 'S')
                    {
                        PointF a = anterior == 'C' || anterior == 'S' ? Reflejo() : aqui;
                        PointF b = Punto(rel), c = Punto(rel);
                        Curva(a, b, c);
                    }
                    else if (o == 'Q') { PointF q = Punto(rel), c = Punto(rel); Cuadratica(q, c); }
                    else if (o == 'T') { PointF q = anterior == 'Q' || anterior == 'T' ? Reflejo() : aqui; Cuadratica(q, Punto(rel)); }
                    else
                    {
                        float rx = Numero(), ry = Numero(), giro = Numero();
                        bool largo = Bandera(), horario = Bandera();
                        Arco(rx, ry, giro, largo, horario, Punto(rel));
                    }
                    anterior = o;
                }
            }

            PointF Reflejo() { return new PointF(2 * aqui.X - control.X, 2 * aqui.Y - control.Y); }

            void Linea(PointF a)
            {
                p.AddLine(aqui, a);
                aqui = a;
            }

            void Curva(PointF a, PointF b, PointF c)
            {
                p.AddBezier(aqui, a, b, c);
                control = b;
                aqui = c;
            }

            void Cuadratica(PointF q, PointF c)
            {
                PointF a = new PointF(aqui.X + (q.X - aqui.X) * 2 / 3, aqui.Y + (q.Y - aqui.Y) * 2 / 3);
                PointF b = new PointF(c.X + (q.X - c.X) * 2 / 3, c.Y + (q.Y - c.Y) * 2 / 3);
                p.AddBezier(aqui, a, b, c);
                control = q;
                aqui = c;
            }

            // arco eliptico de SVG convertido a curvas (formulas del apendice de la especificacion)
            void Arco(float radioX, float radioY, float grados, bool largo, bool horario, PointF fin)
            {
                double rx = Math.Abs(radioX), ry = Math.Abs(radioY);
                if (rx == 0 || ry == 0) { Linea(fin); return; }
                if (fin == aqui) return;
                double fi = grados * Math.PI / 180, cos = Math.Cos(fi), sen = Math.Sin(fi);
                double dx = (aqui.X - fin.X) / 2.0, dy = (aqui.Y - fin.Y) / 2.0;
                double x1 = cos * dx + sen * dy, y1 = -sen * dx + cos * dy;
                double falta = x1 * x1 / (rx * rx) + y1 * y1 / (ry * ry);
                if (falta > 1) { rx *= Math.Sqrt(falta); ry *= Math.Sqrt(falta); }
                double arriba = rx * rx * ry * ry - rx * rx * y1 * y1 - ry * ry * x1 * x1;
                double k = Math.Sqrt(Math.Max(0, arriba / (rx * rx * y1 * y1 + ry * ry * x1 * x1)));
                if (largo == horario) k = -k;
                double cx1 = k * rx * y1 / ry, cy1 = -k * ry * x1 / rx;
                double cx = cos * cx1 - sen * cy1 + (aqui.X + fin.X) / 2.0, cy = sen * cx1 + cos * cy1 + (aqui.Y + fin.Y) / 2.0;
                double desde = Math.Atan2((y1 - cy1) / ry, (x1 - cx1) / rx);
                double barrido = Math.Atan2((-y1 - cy1) / ry, (-x1 - cx1) / rx) - desde;
                if (horario && barrido < 0) barrido += 2 * Math.PI;
                if (!horario && barrido > 0) barrido -= 2 * Math.PI;
                int partes = Math.Max(1, (int)Math.Ceiling(Math.Abs(barrido) / (Math.PI / 2) - 0.001));
                double paso = barrido / partes, h = 4.0 / 3 * Math.Tan(paso / 4);
                for (int n = 0; n < partes; n++)
                {
                    double a = desde + n * paso, b = a + paso;
                    PointF c1 = EnElipse(cx, cy, rx, ry, cos, sen, Math.Cos(a) - h * Math.Sin(a), Math.Sin(a) + h * Math.Cos(a));
                    PointF c2 = EnElipse(cx, cy, rx, ry, cos, sen, Math.Cos(b) + h * Math.Sin(b), Math.Sin(b) - h * Math.Cos(b));
                    PointF c3 = n == partes - 1 ? fin : EnElipse(cx, cy, rx, ry, cos, sen, Math.Cos(b), Math.Sin(b));
                    Curva(c1, c2, c3);
                }
            }

            static PointF EnElipse(double cx, double cy, double rx, double ry, double cos, double sen, double u, double v)
            {
                return new PointF((float)(cx + rx * u * cos - ry * v * sen), (float)(cy + rx * u * sen + ry * v * cos));
            }
        }
    }
}
