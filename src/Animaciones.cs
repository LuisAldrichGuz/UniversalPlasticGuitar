using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;

namespace UniversalPlasticGuitar
{
    // Genera los cuadros PNG de las animaciones y del video de demostración;
    // herramientas\crear_gifs.ps1 y crear_video.ps1 los unen con ffmpeg
    static class Animaciones
    {
        public const int Cuadros = 15;   // por segundo, en los GIF
        const int CuadrosVideo = 30;

        public static void Generar(string carpeta)
        {
            Enlazar(Directory.CreateDirectory(Path.Combine(carpeta, "enlazar")).FullName);
            Consolas(Directory.CreateDirectory(Path.Combine(carpeta, "consolas")).FullName);
            Tocar(Directory.CreateDirectory(Path.Combine(carpeta, "tocando")).FullName);
        }

        static void Guardar(Bitmap bmp, string carpeta, int i)
        {
            using (bmp) bmp.Save(Path.Combine(carpeta, i.ToString("0000") + ".png"), ImageFormat.Png);
        }

        static void Preparar(Graphics g)
        {
            g.Clear(Tema.Fondo);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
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
                    Preparar(g);
                    g.ScaleTransform(factor, factor);
                    Guia.Dibujar(g, new RectangleF(0, 0, Guia.Ancho, Guia.Alto), i / (float)Cuadros, Guia.Wii);
                }
                Guardar(bmp, carpeta, i);
            }
        }

        // las cuatro consolas a la vez, cada una con su nombre
        static void Consolas(string carpeta)
        {
            int total = (int)(Guia.Duracion * Cuadros);
            for (int i = 0; i < total; i++)
            {
                Bitmap bmp = new Bitmap(760, 640);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    Preparar(g);
                    for (int k = 0; k < Guia.Tipos; k++)
                    {
                        float x = 12 + (k % 2) * 376, y = 10 + (k / 2) * 316;
                        Tema.Titulo(g, Guia.Nombre(k), 18, Tema.Texto, new RectangleF(x, y, 360, 28), StringAlignment.Center);
                        RectangleF r = new RectangleF(x, y + 32, Guia.Ancho, Guia.Alto);
                        Guia.Dibujar(g, r, i / (float)Cuadros, k);
                        Tema.Contorno(g, r, 10, Tema.Linea, 1);
                    }
                }
                Guardar(bmp, carpeta, i);
            }
        }

        static readonly int[] patron = { 0, 1, 2, 1, 3, 4, 2, 0 };

        // un patrón sencillo: notas y rasgueo; luego whammy; al final se levanta la guitarra y sale Star Power
        static void Tocada(Estado e, double t)
        {
            e.Soltar();
            int golpe = (int)(t * 2.5);
            double dentro = t * 2.5 - golpe;
            if (t < 4.6 && dentro < 0.65)
            {
                int n = patron[golpe % patron.Length];
                e.Verde = n == 0; e.Rojo = n == 1; e.Amarillo = n == 2; e.Azul = n == 3; e.Naranja = n == 4;
                if (golpe % 5 == 4) e.Verde = e.Amarillo = true;
                if (dentro < 0.35) { if (golpe % 2 == 0) e.Abajo = true; else e.Arriba = true; }
            }
            if (t > 2.4 && t < 4.4) e.Whammy = (int)(50 + 50 * Math.Sin(t * 11));
            if (t >= 4.6) // se levanta el mástil con una nota larga
            {
                e.Verde = e.Rojo = e.Amarillo = true;
                double sube = Math.Min(1, (t - 4.6) / 1.1);
                e.Angulo = (int)(58 * Animador.Suave((float)sube));
                e.Inclinacion = e.Angulo / 2;
                e.Inclinada = e.Angulo > 34;
                e.Whammy = (int)(50 + 50 * Math.Sin(t * 13));
            }
            else e.Angulo = (int)(8 * Math.Sin(t * 1.7));
        }

        static void Tocar(string carpeta)
        {
            using (Ventana v = new Ventana(true))
            {
                Estado e = Programa.Ejemplo(Instrumento.Guitarra, 82);
                Estado[] banda = { e, null, null, null };
                for (int i = 0; i < (int)(7.5 * Cuadros); i++)
                {
                    double t = i / (double)Cuadros;
                    Tocada(e, t);
                    // el primer segundo y medio de pantalla se salta la entrada inicial
                    Guardar(v.Cuadro(Ventana.Tocar, banda, 0, -1, 2 + t, 0, new PointF(-1, -1), 1f, true), carpeta, i);
                }
            }
        }

        // ================================ Video ================================
        const int Franja = 100; // espacio del rótulo, bajo la app

        public static void Video(string carpeta)
        {
            Directory.CreateDirectory(carpeta);
            using (Ventana v = new Ventana(true))
            {
                int cuadro = 0;
                double reloj = 2;
                PointF fuera = new PointF(-1, -1);
                Estado[] nadie = new Estado[4];
                Estado guitarra = Programa.Ejemplo(Instrumento.Guitarra, 82);
                Estado bateria = Programa.Ejemplo(Instrumento.Bateria, 64);
                Estado[] conGuitarra = { guitarra, null, null, null };
                Estado[] conBanda = { guitarra, bateria, null, null };
                string[] registro = Programa.RegistroEjemplo();
                using (v.Capturar(Ventana.Tocar, nadie, 0, registro, 1f, -1)) { }

                // 1. los cuatro puestos libres: se toca el primero
                for (int i = 0; i < 2.2 * CuadrosVideo; i++, reloj += 1.0 / CuadrosVideo)
                {
                    float m = Animador.Suave((float)((i / (double)CuadrosVideo - 0.5) / 1.3));
                    PointF cursor = new PointF(900 - 480 * m, 700 - 480 * m);
                    Escribir(v.Cuadro(Ventana.Tocar, nadie, 0, -1, reloj, 0, cursor, 1f),
                             L.T("1. Toca un puesto libre", "1. Click a free slot"), cursor, carpeta, cuadro++);
                }
                // 2. ¿qué vas a conectar?
                for (int i = 0; i < 2.8 * CuadrosVideo; i++, reloj += 1.0 / CuadrosVideo)
                {
                    float m = Animador.Suave((float)((i / (double)CuadrosVideo - 0.8) / 1.3));
                    PointF cursor = new PointF(520 - 100 * m, 330 - 110 * m);
                    Escribir(v.Cuadro(Ventana.Conexion, nadie, 0, -1, reloj, 0, cursor, 1f),
                             L.T("2. Elige tu consola", "2. Pick your console"), cursor, carpeta, cuadro++);
                }
                // 3. los pasos para enlazar, uno por uno, y listo
                for (int i = 0; i < 10 * CuadrosVideo; i++, reloj += 1.0 / CuadrosVideo)
                {
                    double t = i / (double)CuadrosVideo, paso = Math.Min(t * Guia.Duracion / 9.2, Guia.Duracion - 0.1);
                    bool ya = paso > Guia.Inicio(3) + 0.4;
                    Escribir(v.Cuadro(Ventana.Conexion, ya ? conGuitarra : nadie, 0, Guia.Wii, reloj, paso, fuera, 1f),
                             ya ? L.T("Conectado: sin PIN ni programas raros", "Connected: no PIN, no odd tools")
                                : L.T("3. Sigue los pasos: enlazar sin PIN", "3. Follow the steps: pairing without a PIN"), fuera, carpeta, cuadro++);
                }
                // 3. tocando
                for (int i = 0; i < 8 * CuadrosVideo; i++, reloj += 1.0 / CuadrosVideo)
                {
                    double t = i / (double)CuadrosVideo;
                    Tocada(guitarra, t);
                    Escribir(v.Cuadro(Ventana.Tocar, conGuitarra, 0, -1, reloj, 0, fuera, 1f, true),
                             t < 2.4 ? L.T("Trastes y rasgueo en vivo", "Frets and strum, live")
                             : t < 4.6 ? "Whammy" : L.T("Levanta la guitarra: Star Power", "Raise the guitar: Star Power"), fuera, carpeta, cuadro++);
                }
                // 4. batería, hasta cuatro jugadores
                for (int i = 0; i < 3.5 * CuadrosVideo; i++, reloj += 1.0 / CuadrosVideo)
                {
                    int golpe = i / 8;
                    bool si = i % 8 < 4;
                    bateria.Soltar();
                    bateria.Rojo = si && golpe % 4 == 0;
                    bateria.Amarillo = si && golpe % 2 == 0;
                    bateria.Azul = si && golpe % 4 == 2;
                    bateria.Verde = si && golpe % 8 == 7;
                    bateria.Naranja = si && golpe % 8 == 3;
                    bateria.Pedal = si && golpe % 4 == 1;
                    guitarra.Soltar();
                    guitarra.Verde = si && golpe % 3 == 0; guitarra.Rojo = si && golpe % 3 == 1; guitarra.Amarillo = si && golpe % 3 == 2;
                    guitarra.Abajo = si;
                    Escribir(v.Cuadro(Ventana.Tocar, conBanda, 0, -1, reloj, 0, fuera, 1f),
                             L.T("Batería también, hasta 4 jugadores", "Drums too, up to 4 players"), fuera, carpeta, cuadro++);
                }
                // 5. prueba de botones
                guitarra.Soltar();
                for (int i = 0; i < 4 * CuadrosVideo; i++, reloj += 1.0 / CuadrosVideo)
                {
                    int k = i / 9;
                    bool si = i % 9 < 6;
                    guitarra.Soltar();
                    guitarra.Verde = si && k == 0; guitarra.Rojo = si && k == 1; guitarra.Amarillo = si && k == 2;
                    guitarra.Azul = si && k == 3; guitarra.Naranja = si && k == 4; guitarra.Arriba = si && k == 5;
                    guitarra.Abajo = si && k == 6; guitarra.Mas = si && k == 7; guitarra.Menos = si && k == 8;
                    if (si && k == 9) guitarra.Whammy = 100;
                    if (si && k == 10) { guitarra.Angulo = 45; guitarra.Inclinacion = 22; }
                    if (si && k == 11) guitarra.StickX = 60;
                    Escribir(v.Cuadro(Ventana.Probar, conGuitarra, 0, -1, reloj, 0, fuera, 1f),
                             L.T("¿Algo no jala? Pruébalo botón por botón", "Something off? Test it button by button"), fuera, carpeta, cuadro++);
                }
                // 6. listo para jugar
                guitarra.Soltar();
                for (int i = 0; i < 2.8 * CuadrosVideo; i++, reloj += 1.0 / CuadrosVideo)
                    Escribir(v.Cuadro(Ventana.Jugar, conBanda, 0, -1, reloj, 0, fuera, 1f),
                             L.T("Listo: abre Clone Hero o YARG", "Ready: open Clone Hero or YARG"), fuera, carpeta, cuadro++);
                // 7. cierre
                for (int i = 0; i < 3 * CuadrosVideo; i++) Guardar(Cierre(i / (float)CuadrosVideo), carpeta, cuadro++);
            }
        }

        // pone la app arriba, el cursor encima y el rótulo en una franja inferior
        static void Escribir(Bitmap app, string rotulo, PointF cursor, string carpeta, int i)
        {
            Bitmap bmp = new Bitmap(app.Width, app.Height + Franja);
            using (app)
            using (Graphics g = Graphics.FromImage(bmp))
            {
                Preparar(g);
                g.DrawImageUnscaled(app, 0, 0);
                if (cursor.X >= 0)
                {
                    PointF[] c =
                    {
                        new PointF(cursor.X, cursor.Y), new PointF(cursor.X, cursor.Y + 30), new PointF(cursor.X + 8, cursor.Y + 23),
                        new PointF(cursor.X + 14, cursor.Y + 35), new PointF(cursor.X + 21, cursor.Y + 31), new PointF(cursor.X + 15, cursor.Y + 20),
                        new PointF(cursor.X + 24, cursor.Y + 20)
                    };
                    g.FillPolygon(Brushes.White, c);
                    g.DrawPolygon(Pens.Black, c);
                }
                using (SolidBrush b = new SolidBrush(Tema.Marca)) g.FillRectangle(b, 0, app.Height, bmp.Width, 4);
                Tema.Titulo(g, rotulo, 32, Color.White, new RectangleF(0, app.Height + 4, bmp.Width, Franja - 4), StringAlignment.Center);
            }
            Guardar(bmp, carpeta, i);
        }

        static Bitmap Cierre(float t)
        {
            Bitmap bmp = new Bitmap(Ventana.Ancho, Ventana.Alto + Franja);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                Preparar(g);
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                float a = Animador.Suave(t / 0.6f);
                Dibujo.Foco(g, new RectangleF(120, 120, 800, 620));
                Image logo = Tema.LogoDe(180);
                if (logo != null) g.DrawImage(logo, new RectangleF(430, 150 + 30 * (1 - a), 180, 180));
                Tema.Titulo(g, "Universal Plastic Guitar", 58, Tema.Texto, new RectangleF(0, 370, bmp.Width, 76), StringAlignment.Center);
                Tema.Escribir(g, L.T("Tus guitarras y baterías de plástico en la PC", "Your plastic guitars and drums on PC"), 26, false, Tema.Gris,
                              new RectangleF(0, 452, bmp.Width, 40), StringAlignment.Center);
                Tema.Titulo(g, L.T("Gratis y de código abierto", "Free and open source"), 24, Tema.RojoClaro, new RectangleF(0, 560, bmp.Width, 36), StringAlignment.Center);
                Tema.Escribir(g, "github.com/LuisAldrichGuz/UniversalPlasticGuitar", 24, false, Color.White, new RectangleF(0, 610, bmp.Width, 36), StringAlignment.Center);
            }
            return bmp;
        }
    }
}
