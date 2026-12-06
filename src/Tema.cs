using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;

namespace UniversalPlasticGuitar
{
    // Estilo sobrio con la paleta de luisaldrichguz.net: carmín sobre negro, superficies planas
    // con borde fino, esquinas suaves y tipografía del sistema.
    static class Tema
    {
        public static readonly Color Fondo = Color.FromArgb(11, 9, 10);          // --dark
        public static readonly Color Lateral = Color.FromArgb(16, 17, 19);
        public static readonly Color Panel = Color.FromArgb(22, 26, 29);         // --darker
        public static readonly Color Control = Color.FromArgb(34, 39, 44);
        public static readonly Color Linea = Color.FromArgb(43, 49, 55);
        public static readonly Color Marca = Color.FromArgb(200, 16, 46);        // --color-primary
        public static readonly Color RojoOscuro = Color.FromArgb(109, 0, 18);    // --red-dark
        public static readonly Color RojoClaro = Color.FromArgb(255, 107, 107);  // --red-light
        public static readonly Color Texto = Color.FromArgb(249, 249, 249);
        public static readonly Color Gris = Color.FromArgb(211, 211, 211);       // --light-gray
        public static readonly Color Tenue = Color.FromArgb(134, 140, 147);
        public static readonly Color Sombra = Color.FromArgb(60, 0, 0, 0);
        // colores que representan un dato (trastes, pila, Star Power)
        public static readonly Color Bien = Color.FromArgb(61, 203, 122);
        public static readonly Color Aviso = Color.FromArgb(232, 163, 61);
        public static readonly Color Cian = Color.FromArgb(70, 205, 245);
        public static readonly Color[] Trastes =
        {
            Color.FromArgb(40, 190, 82), Color.FromArgb(226, 44, 52), Color.FromArgb(246, 202, 34),
            Color.FromArgb(36, 120, 238), Color.FromArgb(244, 130, 22)
        };

        public static readonly Image Logo = CargarLogo();
        static Bitmap logoChico;

        static Image CargarLogo()
        {
            Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo");
            return s == null ? null : Image.FromStream(s);
        }

        // el logo ya reducido, para no escalar la imagen grande en cada cuadro
        public static Image LogoDe(int lado)
        {
            if (Logo == null) return null;
            if (logoChico != null && logoChico.Width == lado) return logoChico;
            if (logoChico != null) logoChico.Dispose();
            logoChico = new Bitmap(lado, lado);
            using (Graphics g = Graphics.FromImage(logoChico))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(Logo, 0, 0, lado, lado);
            }
            return logoChico;
        }

        public static Color Mezcla(Color a, Color b, float t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return Color.FromArgb((int)(a.A + (b.A - a.A) * t), (int)(a.R + (b.R - a.R) * t),
                                  (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        public static GraphicsPath Redondo(RectangleF r, float radio)
        {
            GraphicsPath p = new GraphicsPath();
            float d = Math.Max(0.1f, Math.Min(radio * 2, Math.Min(r.Width, r.Height)));
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Rellenar(Graphics g, GraphicsPath p, Color c, float sombra)
        {
            if (sombra > 0)
                using (GraphicsPath s = (GraphicsPath)p.Clone())
                using (Matrix m = new Matrix())
                {
                    m.Translate(0, sombra * 0.5f);
                    s.Transform(m);
                    using (SolidBrush b = new SolidBrush(Sombra)) g.FillPath(b, s);
                }
            using (SolidBrush b = new SolidBrush(c)) g.FillPath(b, p);
        }

        public static void Forma(Graphics g, GraphicsPath p, Color c, float sombra)
        {
            using (p) Rellenar(g, p, c, sombra);
        }

        public static void Redonda(Graphics g, RectangleF r, float radio, Color c)
        {
            Forma(g, Redondo(r, radio), c, 0);
        }

        public static void Contorno(Graphics g, RectangleF r, float radio, Color c, float grosor)
        {
            using (GraphicsPath p = Redondo(r, radio))
            using (Pen pen = new Pen(c, grosor)) g.DrawPath(pen, p);
        }

        public static void Circulo(Graphics g, float x, float y, float radio, Color c)
        {
            using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, x - radio, y - radio, radio * 2, radio * 2);
        }

        public static void Aro(Graphics g, float x, float y, float radio, Color c, float grosor)
        {
            using (Pen p = new Pen(c, grosor)) g.DrawEllipse(p, x - radio, y - radio, radio * 2, radio * 2);
        }

        static void Dibujar(Graphics g, string s, Font f, Color c, RectangleF r, StringAlignment h)
        {
            using (StringFormat sf = new StringFormat())
            using (SolidBrush b = new SolidBrush(c))
            {
                sf.Alignment = h;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.DrawString(s, f, b, r, sf);
            }
        }

        public static void Escribir(Graphics g, string s, float tam, bool negrita, Color c, RectangleF r, StringAlignment h)
        {
            using (Font f = new Font("Segoe UI", tam, negrita ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
                Dibujar(g, s, f, c, r, h);
        }

        // texto de varias líneas, centrado a lo alto
        public static void Parrafo(Graphics g, string s, float tam, Color c, RectangleF r)
        {
            using (Font f = new Font("Segoe UI", tam, FontStyle.Regular, GraphicsUnit.Pixel))
            using (StringFormat sf = new StringFormat())
            using (SolidBrush b = new SolidBrush(c))
            {
                sf.LineAlignment = StringAlignment.Center;
                sf.Trimming = StringTrimming.EllipsisWord;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.DrawString(s, f, b, r, sf);
            }
        }

        // títulos y botones
        public static void Titulo(Graphics g, string s, float tam, Color c, RectangleF r, StringAlignment h)
        {
            using (Font f = new Font("Segoe UI Semibold", tam, FontStyle.Regular, GraphicsUnit.Pixel))
                Dibujar(g, s, f, c, r, h);
        }
    }
}
