using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("WiiGuitar LAGG")]
[assembly: AssemblyProduct("WiiGuitar LAGG")]
[assembly: AssemblyDescription("Guitarra de Wii en la PC, sin PIN")]
[assembly: AssemblyCopyright("MIT - LAGG")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace WiiGuitarLAGG
{
    static class Programa
    {
        [DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main(string[] args)
        {
            SetProcessDPIAware();
            Application.EnableVisualStyles();

            // WiiGuitarLAGG.exe --capturas carpeta  : genera las imágenes de la documentación
            if (args.Length == 2 && args[0] == "--capturas") { Capturas(args[1]); return; }

            bool nuevo;
            using (Mutex m = new Mutex(true, "WiiGuitarLAGG_unica", out nuevo))
            {
                if (!nuevo) { MessageBox.Show("WiiGuitar LAGG ya está abierta (revisa la bandeja junto al reloj).", "WiiGuitar LAGG"); return; }
                Application.Run(new Ventana(false));
            }
        }

        static void Capturas(string carpeta)
        {
            Directory.CreateDirectory(carpeta);
            using (Ventana v = new Ventana(true))
            {
                Estado tocando = new Estado();
                tocando.Conectado = tocando.Guitarra = true;
                tocando.Bateria = 82;
                tocando.Verde = tocando.Amarillo = tocando.Abajo = true;
                tocando.Whammy = 65;
                tocando.StickX = 46; tocando.StickY = 40;
                tocando.Inclinacion = 11;
                Guardar(v.Capturar(tocando, new string[] { "Control conectado.", "Guitarra detectada." }, false, 1.5f), carpeta, "tocando.png");

                Estado estrella = new Estado();
                estrella.Conectado = estrella.Guitarra = true;
                estrella.Bateria = 82;
                estrella.Rojo = estrella.Azul = estrella.Naranja = estrella.Arriba = estrella.Inclinada = true;
                estrella.Inclinacion = 26;
                Guardar(v.Capturar(estrella, new string[] { "Control conectado.", "Guitarra detectada." }, false, 1.5f), carpeta, "star-power.png");

                Guardar(v.Capturar(new Estado(), new string[] { "Si el control ya está enlazado se conecta solo. Si no, pulsa Enlazar control." }, false, 1.5f), carpeta, "inicio.png");
                Guardar(v.Capturar(tocando, new string[] { "Control conectado.", "Guitarra detectada." }, true, 1.5f), carpeta, "teclas.png");
            }
        }

        static void Guardar(Bitmap bmp, string carpeta, string nombre)
        {
            using (bmp) bmp.Save(Path.Combine(carpeta, nombre), ImageFormat.Png);
        }
    }
}
