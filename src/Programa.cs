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
[assembly: AssemblyDescription("Guitarra y bateria de Wii en la PC")]
[assembly: AssemblyCopyright("MIT - LAGG")]
[assembly: AssemblyVersion("1.2.0.0")]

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

            // WiiGuitarLAGG.exe --apagar  : apaga el control y sale, sin abrir la ventana
            if (args.Length == 1 && args[0] == "--apagar") { Bluetooth.Apagar(0); return; }

            // WiiGuitarLAGG.exe --gifs carpeta  : cuadros de las animaciones de la documentación
            if (args.Length == 2 && args[0] == "--gifs") { Animaciones.Generar(args[1]); return; }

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
                Estado tocando = Ejemplo(Instrumento.Guitarra, 82);
                tocando.Verde = tocando.Amarillo = tocando.Abajo = true;
                tocando.Whammy = 65;
                tocando.StickX = 46; tocando.StickY = 40;
                tocando.Inclinacion = 11;
                Estado bateria = Ejemplo(Instrumento.Bateria, 64);
                bateria.Rojo = bateria.Amarillo = bateria.Pedal = true;

                string[] registro =
                {
                    "19:30:02   Listo. Jugador 1: teclado. Jugadores 2 a 4: mando virtual.",
                    "19:30:09   Buscando... presiona el botón ROJO (o 1 + 2) y repítelo si las luces se apagan.",
                    "19:30:12   Encontrado: Nintendo RVL-CNT-01. Enlazando...",
                    "19:30:13   Clave automática: botón rojo = 0 (0 es correcto).",
                    "19:30:16   Enlazado. Esperando que responda...",
                    "19:30:16   J1: control conectado.",
                    "19:30:16   ¡Control enlazado!",
                    "19:30:18   J1: guitarra detectada.",
                    "19:31:04   J2: control conectado.",
                    "19:31:06   J2: batería detectada."
                };
                Estado[] banda = { tocando, bateria, Ejemplo(Instrumento.Guitarra, 45), null };
                Guardar(v.Capturar(Ventana.Tocar, banda, 0, registro, 1.5f), carpeta, "tocando.png");
                Guardar(v.Capturar(Ventana.Tocar, banda, 1, registro, 1.5f), carpeta, "bateria.png");

                Estado estrella = Ejemplo(Instrumento.Guitarra, 82);
                estrella.Rojo = estrella.Azul = estrella.Naranja = estrella.Arriba = estrella.Inclinada = true;
                estrella.Inclinacion = 26;
                Estado[] solo = { estrella, null, null, null };
                Guardar(v.Capturar(Ventana.Tocar, solo, 0, registro, 1.5f), carpeta, "star-power.png");
                Guardar(v.Capturar(Ventana.Ajustes, solo, 0, registro, 1.5f), carpeta, "ajustes.png");
                Guardar(v.Capturar(Ventana.Tocar, new Estado[4], 0, registro, 1.5f), carpeta, "inicio.png");
                Guardar(v.Capturar(Ventana.Conexion, banda, 0, registro, 1.5f), carpeta, "conexion.png");
                Guardar(v.Capturar(Ventana.Teclas, banda, 0, registro, 1.5f), carpeta, "teclas.png");
            }
        }

        static Estado Ejemplo(Instrumento tipo, int pila)
        {
            Estado e = new Estado();
            e.Conectado = true;
            e.Tipo = tipo;
            e.Bateria = pila;
            return e;
        }

        static void Guardar(Bitmap bmp, string carpeta, string nombre)
        {
            using (bmp) bmp.Save(Path.Combine(carpeta, nombre), ImageFormat.Png);
        }
    }
}
