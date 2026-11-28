using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace WiiGuitarLAGG
{
    // Estilo visual de luisaldrichguz.net: rojo carmín sobre negro, esquinas cortadas en superficies,
    // paralelogramos en controles, tipografía pixel en títulos y sombras duras sin difuminado.
    static class Tema
    {
        public static readonly Color Fondo = Color.FromArgb(11, 9, 10);          // --dark
        public static readonly Color Panel = Color.FromArgb(22, 26, 29);         // --darker
        public static readonly Color Control = Color.FromArgb(40, 45, 50);
        public static readonly Color Marca = Color.FromArgb(200, 16, 46);        // --color-primary
        public static readonly Color RojoOscuro = Color.FromArgb(109, 0, 18);    // --red-dark
        public static readonly Color RojoClaro = Color.FromArgb(255, 107, 107);  // --red-light
        public static readonly Color Texto = Color.FromArgb(249, 249, 249);
        public static readonly Color Gris = Color.FromArgb(211, 211, 211);       // --light-gray
        public static readonly Color Tenue = Color.FromArgb(128, 130, 134);
        public static readonly Color Sombra = Color.FromArgb(150, 0, 0, 0);
        // colores que representan un dato (trastes, pila, Star Power)
        public static readonly Color Bien = Color.FromArgb(72, 222, 132);
        public static readonly Color Cian = Color.FromArgb(70, 220, 255);
        public static readonly Color[] Trastes =
        {
            Color.FromArgb(46, 204, 85), Color.FromArgb(240, 45, 52), Color.FromArgb(255, 212, 36),
            Color.FromArgb(40, 132, 255), Color.FromArgb(255, 138, 20)
        };

        static readonly PrivateFontCollection privadas = new PrivateFontCollection();
        static readonly FontFamily pixel = CargarPixel();
        public static readonly Image Logo = CargarLogo();

        // Symtext es una fuente comercial: no se distribuye con la app. Se usa si está en la carpeta
        // "fuentes" (junto al programa o en %APPDATA%\WiiGuitarLAGG); si no, Segoe UI en negrita.
        static FontFamily CargarPixel()
        {
            string[] rutas =
            {
                Path.Combine(Application.StartupPath, "fuentes", "Symtext.ttf"),
                Path.Combine(Config.Carpeta, "fuentes", "Symtext.ttf")
            };
            foreach (string ruta in rutas)
            {
                try
                {
                    if (!File.Exists(ruta)) continue;
                    privadas.AddFontFile(ruta);
                    if (privadas.Families.Length > 0) return privadas.Families[0];
                }
                catch (Exception) { }
            }
            return null;
        }

        static Image CargarLogo()
        {
            Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo");
            return s == null ? null : Image.FromStream(s);
        }

        static Bitmap logoChico;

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
            return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        // superficie: esquina superior izquierda cortada
        public static GraphicsPath Cortada(RectangleF r, float corte)
        {
            GraphicsPath p = new GraphicsPath();
            p.AddPolygon(new PointF[]
            {
                new PointF(r.X + corte, r.Y), new PointF(r.Right, r.Y), new PointF(r.Right, r.Bottom),
                new PointF(r.X, r.Bottom), new PointF(r.X, r.Y + corte)
            });
            return p;
        }

        // control: paralelogramo
        public static GraphicsPath Para(RectangleF r, float sesgo)
        {
            GraphicsPath p = new GraphicsPath();
            p.AddPolygon(new PointF[]
            {
                new PointF(r.X, r.Y), new PointF(r.Right - sesgo, r.Y),
                new PointF(r.Right, r.Bottom), new PointF(r.X + sesgo, r.Bottom)
            });
            return p;
        }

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

        public static void Rellenar(Graphics g, GraphicsPath p, Color c, float sombra)
        {
            if (sombra > 0)
                using (GraphicsPath s = (GraphicsPath)p.Clone())
                using (Matrix m = new Matrix())
                {
                    m.Translate(sombra, sombra);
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

        public static void Circulo(Graphics g, float x, float y, float radio, Color c)
        {
            using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, x - radio, y - radio, radio * 2, radio * 2);
        }

        public static void Aro(Graphics g, float x, float y, float radio, Color c, float grosor)
        {
            using (Pen p = new Pen(c, grosor)) g.DrawEllipse(p, x - radio, y - radio, radio * 2, radio * 2);
        }

        static void Dibujar(Graphics g, string s, Font f, Color c, RectangleF r, StringAlignment h, float sombra)
        {
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = h;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                sf.Trimming = StringTrimming.EllipsisCharacter;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                if (sombra > 0)
                    using (SolidBrush b = new SolidBrush(Sombra))
                        g.DrawString(s, f, b, new RectangleF(r.X + sombra, r.Y + sombra, r.Width, r.Height), sf);
                using (SolidBrush b = new SolidBrush(c)) g.DrawString(s, f, b, r, sf);
            }
        }

        // texto corrido
        public static void Escribir(Graphics g, string s, float tam, bool negrita, Color c, RectangleF r, StringAlignment h)
        {
            using (Font f = new Font("Segoe UI", tam, negrita ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel))
                Dibujar(g, s, f, c, r, h, 0);
        }

        // títulos y botones, en la tipografía de la marca
        public static void Titulo(Graphics g, string s, float tam, Color c, RectangleF r, StringAlignment h, float sombra)
        {
            using (Font f = pixel != null ? new Font(pixel, tam, FontStyle.Regular, GraphicsUnit.Pixel)
                                          : new Font("Segoe UI", tam, FontStyle.Bold, GraphicsUnit.Pixel))
                Dibujar(g, s.ToUpper(), f, c, r, h, sombra);
        }
    }
}
