using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace WiiGuitarLAGG
{
    // Genera los cuadros PNG de las animaciones; herramientas\crear_gifs.ps1 los une en GIF
    static class Animaciones
    {
        public const int Cuadros = 15; // por segundo

        public static void Generar(string carpeta)
        {
            Enlazar(Directory.CreateDirectory(Path.Combine(carpeta, "enlazar")).FullName);
            Tocar(Directory.CreateDirectory(Path.Combine(carpeta, "tocando")).FullName);
        }

        static void Guardar(Bitmap bmp, string carpeta, int i)
        {
            using (bmp) bmp.Save(Path.Combine(carpeta, i.ToString("0000") + ".png"), ImageFormat.Png);
        }

        static void Enlazar(string carpeta)
        {
            const float factor = 2f;
            int total = (int)(Guia.Duracion * Cuadros);
            for (int i = 0; i < total; i++)
            {
                Bitmap bmp = new Bitmap((int)(Guia.Ancho * factor), (int)(Guia.Alto * factor));
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Tema.Fondo);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.ScaleTransform(factor, factor);
                    Guia.Dibujar(g, new RectangleF(0, 0, Guia.Ancho, Guia.Alto), i / (float)Cuadros);
                }
                Guardar(bmp, carpeta, i);
            }
        }

        // una guitarra tocando un patrón sencillo: notas, rasgueo, whammy y Star Power
        static void Tocar(string carpeta)
        {
            int[] patron = { 0, 1, 2, 1, 3, 4, 2, 0 };
            using (Ventana v = new Ventana(true))
            {
                Estado e = new Estado();
                e.Conectado = true;
                e.Tipo = Instrumento.Guitarra;
                e.Bateria = 82;
                Estado[] banda = { e, null, null, null };
                for (int i = 0; i < 8 * Cuadros; i++)
                {
                    double t = i / (double)Cuadros;
                    e.Soltar();
                    int golpe = (int)(t * 2.5);
                    double dentro = t * 2.5 - golpe;
                    if (t < 6 && dentro < 0.65)
                    {
                        int n = patron[golpe % patron.Length];
                        e.Verde = n == 0; e.Rojo = n == 1; e.Amarillo = n == 2; e.Azul = n == 3; e.Naranja = n == 4;
                        if (golpe % 5 == 4) e.Verde = e.Amarillo = true;
                        if (dentro < 0.35) { if (golpe % 2 == 0) e.Abajo = true; else e.Arriba = true; }
                    }
                    if (t > 3.2 && t < 4.8) e.Whammy = (int)(50 + 50 * Math.Sin(t * 11));
                    if (t >= 6) // nota larga con Star Power
                    {
                        e.Verde = e.Rojo = e.Amarillo = true;
                        e.Inclinada = true;
                        e.Inclinacion = 26;
                        e.Whammy = (int)(50 + 50 * Math.Sin(t * 13));
                    }
                    // el primer segundo y medio de pantalla se salta la entrada inicial
                    Guardar(v.Cuadro(banda, 0, 2 + t, 1f), carpeta, i);
                }
            }
        }
    }
}
