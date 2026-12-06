using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;

namespace UniversalPlasticGuitar
{
    // Banners de cada consola con su logotipo y los juegos que tienen instrumentos para ella.
    // Los logotipos (assets\logos) son marcas de sus duenos; ver AVISOS-TERCEROS.md
    static class Logos
    {
        static readonly Dictionary<string, Image> originales = new Dictionary<string, Image>();
        static readonly Dictionary<string, Bitmap> reducidos = new Dictionary<string, Bitmap>();

        static string Consola(int tipo)
        {
            return tipo == Guia.Wii ? "wii" : tipo == Guia.PlayStation ? "playstation" : tipo == Guia.Xbox360 ? "xbox360" : "xboxone";
        }

        static string[] JuegosDe(int tipo)
        {
            if (tipo == Guia.Wii) return new string[] { "guitarhero" };
            if (tipo == Guia.XboxOne) return new string[] { "rockband", "guitarherolive" };
            return new string[] { "guitarhero", "rockband", "guitarherolive" };
        }

        public static string NombresJuegos(int tipo)
        {
            return tipo == Guia.Wii ? "Guitar Hero" : tipo == Guia.XboxOne ? "Rock Band 4 · Guitar Hero Live" : "Guitar Hero · Rock Band · Guitar Hero Live";
        }

        // el banner de la consola, con su color y su logotipo
        public static void Dibujar(Graphics g, int tipo, RectangleF area, float realce)
        {
            Color arriba = tipo == Guia.Wii ? Color.FromArgb(252, 253, 255) : tipo == Guia.PlayStation ? Color.FromArgb(0, 100, 205)
                         : tipo == Guia.Xbox360 ? Color.FromArgb(250, 252, 249) : Color.FromArgb(22, 136, 22);
            Color abajo = tipo == Guia.Wii ? Color.FromArgb(214, 220, 229) : tipo == Guia.PlayStation ? Color.FromArgb(0, 44, 128)
                        : tipo == Guia.Xbox360 ? Color.FromArgb(212, 221, 210) : Color.FromArgb(10, 86, 14);

            using (GraphicsPath forma = Tema.Redondo(area, Math.Min(12, area.Height / 6)))
            using (LinearGradientBrush b = new LinearGradientBrush(new PointF(area.X, area.Y - 1), new PointF(area.X, area.Bottom + 1), arriba, abajo))
            {
                g.FillPath(b, forma);
                GraphicsState antes = g.Save();
                g.SetClip(forma, CombineMode.Intersect);
                // reflejo en diagonal, que crece al pasar el raton
                using (SolidBrush luz = new SolidBrush(Color.FromArgb((int)(14 + 24 * realce), 255, 255, 255)))
                    g.FillPolygon(luz, new PointF[]
                    {
                        new PointF(area.X, area.Y), new PointF(area.X + area.Width * (0.5f + 0.12f * realce), area.Y),
                        new PointF(area.X + area.Width * (0.22f + 0.12f * realce), area.Bottom), new PointF(area.X, area.Bottom)
                    });
                float ancho = area.Width * (tipo == Guia.Wii ? 0.46f : 0.72f), alto = area.Height * (tipo == Guia.Wii ? 0.62f : 0.56f);
                Imagen(g, Consola(tipo), new RectangleF(area.X + (area.Width - ancho) / 2, area.Y + (area.Height - alto) / 2, ancho, alto));
                g.Restore(antes);
            }
        }

        // franja oscura con los logotipos de los juegos
        public static void DibujarJuegos(Graphics g, int tipo, RectangleF area)
        {
            Tema.Redonda(g, area, 10, Tema.Fondo);
            string[] juegos = JuegosDe(tipo);
            float suma = 0;
            foreach (string j in juegos) suma += Peso(j);
            float unidad = Math.Min(area.Width / suma, area.Width / 3), x = area.X + (area.Width - suma * unidad) / 2;
            foreach (string j in juegos)
            {
                float w = Peso(j) * unidad;
                Imagen(g, j, new RectangleF(x + 7, area.Y + 9, w - 14, area.Height - 18));
                x += w;
            }
        }

        // el logotipo alargado necesita mas ancho que los otros
        static float Peso(string juego) { return juego == "guitarherolive" ? 1.45f : 1; }

        static Image Original(string nombre)
        {
            Image i;
            if (originales.TryGetValue(nombre, out i)) return i;
            Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo_" + nombre);
            i = s == null ? null : Image.FromStream(s);
            originales[nombre] = i;
            return i;
        }

        // centrado en la caja sin deformarse; se guarda ya reducido para no escalar en cada cuadro
        static void Imagen(Graphics g, string nombre, RectangleF caja)
        {
            Image o = Original(nombre);
            if (o == null) return;
            float s = Math.Min(caja.Width / o.Width, caja.Height / o.Height);
            RectangleF r = new RectangleF(caja.X + (caja.Width - o.Width * s) / 2, caja.Y + (caja.Height - o.Height * s) / 2, o.Width * s, o.Height * s);
            float escala;
            using (Matrix m = g.Transform) escala = Math.Abs(m.Elements[0]);
            int w = Math.Max(1, (int)Math.Ceiling(r.Width * escala)), h = Math.Max(1, (int)Math.Ceiling(r.Height * escala));
            Bitmap chico;
            string clave = nombre + w;
            if (!reducidos.TryGetValue(clave, out chico))
            {
                if (reducidos.Count > 60)
                {
                    foreach (Bitmap v in reducidos.Values) v.Dispose();
                    reducidos.Clear();
                }
                chico = new Bitmap(w, h);
                using (Graphics c = Graphics.FromImage(chico))
                {
                    c.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    c.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    c.DrawImage(o, new Rectangle(0, 0, w, h));
                }
                reducidos[clave] = chico;
            }
            g.DrawImage(chico, r);
        }
    }
}
