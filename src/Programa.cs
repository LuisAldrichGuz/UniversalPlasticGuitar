using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Universal Plastic Guitar")]
[assembly: AssemblyProduct("Universal Plastic Guitar")]
[assembly: AssemblyDescription("Guitarras y baterias de ritmo en la PC")]
[assembly: AssemblyCopyright("MIT")]
[assembly: AssemblyVersion("2.0.0.0")]

namespace UniversalPlasticGuitar
{
    static class Programa
    {
        public const string Version = "2.0";

        [DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main(string[] args)
        {
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            string orden = args.Length > 0 ? args[0] : "";
            if (args.Length > 2) L.Ingles = args[2] == "en"; // idioma de las imágenes

            // UniversalPlasticGuitar.exe --capturas carpeta [es|en] : imágenes de la documentación
            if (args.Length >= 2 && orden == "--capturas") { if (args.Length == 2) L.Ingles = false; Capturas(args[1]); return; }

            // UniversalPlasticGuitar.exe --gifs carpeta [es|en]   : cuadros de las animaciones
            if (args.Length >= 2 && orden == "--gifs") { if (args.Length == 2) L.Ingles = false; Animaciones.Generar(args[1]); return; }

            // UniversalPlasticGuitar.exe --video carpeta [es|en]  : cuadros del video de demostración
            if (args.Length >= 2 && orden == "--video") { if (args.Length == 2) L.Ingles = false; Animaciones.Video(args[1]); return; }

            // UniversalPlasticGuitar.exe --apagar  : apaga el control y sale, sin abrir la ventana
            if (args.Length == 1 && orden == "--apagar") { Bluetooth.Apagar(0); return; }

            // UniversalPlasticGuitar.exe --probar archivo : comprueba la lectura de cada instrumento
            if (args.Length == 2 && orden == "--probar") { L.Ingles = false; Environment.Exit(Pruebas.Ejecutar(args[1])); }

            string idioma = Config.Cargar().Idioma;
            if (idioma.Length > 0) L.Ingles = idioma == "en";

            // lo usa Windows desde «Aplicaciones instaladas»
            if (orden == "--desinstalar") { Desinstalar.Ejecutar(); return; }

            bool nuevo;
            using (Mutex m = new Mutex(true, "UniversalPlasticGuitar_unica", out nuevo))
            {
                if (!nuevo)
                {
                    MessageBox.Show(L.T("Universal Plastic Guitar ya está abierta (revisa la bandeja junto al reloj).",
                                        "Universal Plastic Guitar is already open (check the tray next to the clock)."), "Universal Plastic Guitar");
                    return;
                }
                Application.Run(new Ventana(false));
            }
        }

        public static string[] RegistroEjemplo()
        {
            return new string[]
            {
                "19:30:02   " + L.T("Listo. Jugador 1: teclado. Jugadores 2 a 4: mando virtual.", "Ready. Player 1: keyboard. Players 2 to 4: virtual gamepad."),
                "19:30:09   " + L.T("Buscando... presiona el botón ROJO (o 1 + 2).", "Searching... press the RED button (or 1 + 2)."),
                "19:30:12   " + L.T("Encontrado: Nintendo RVL-CNT-01. Enlazando...", "Found: Nintendo RVL-CNT-01. Pairing..."),
                "19:30:16   " + L.T("Enlazado. Esperando que responda...", "Paired. Waiting for it to answer..."),
                "19:30:16   " + L.T("J1: control conectado.", "J1: remote connected."),
                "19:30:16   " + L.T("¡Control enlazado!", "Remote paired!"),
                "19:30:18   " + L.T("J1: guitarra detectada.", "J1: guitar detected."),
                "19:31:06   " + L.T("J2: batería detectada.", "J2: drum kit detected.")
            };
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
                tocando.Angulo = 14;
                Estado bateria = Ejemplo(Instrumento.Bateria, 64);
                bateria.Rojo = bateria.Amarillo = bateria.Pedal = true;

                string[] registro = RegistroEjemplo();
                Estado[] banda = { tocando, bateria, Ejemplo(Instrumento.Guitarra, 45), null };
                Estado[] nadie = new Estado[4];
                Guardar(v.Capturar(Ventana.Tocar, banda, 0, registro, 1.5f, -1), carpeta, "cuadricula.png");
                Guardar(v.Capturar(Ventana.Tocar, banda, 0, registro, 1.5f, -1, true), carpeta, "tocando.png");
                Guardar(v.Capturar(Ventana.Tocar, banda, 1, registro, 1.5f, -1, true), carpeta, "bateria.png");

                Estado live = Ejemplo(Instrumento.GuitarraLive, -1);
                live.Origen = "USB";
                live.Verde = live.Rojo = live.Pedal = live.Abajo = true;
                live.Whammy = 55;
                live.Angulo = 22;
                Guardar(v.Capturar(Ventana.Tocar, new Estado[] { live, tocando, null, null }, 0, registro, 1.5f, -1, true), carpeta, "live.png");

                Estado estrella = Ejemplo(Instrumento.Guitarra, 82);
                estrella.Rojo = estrella.Azul = estrella.Naranja = estrella.Arriba = estrella.Inclinada = true;
                estrella.Inclinacion = 26;
                estrella.Angulo = 52;
                Estado[] solo = { estrella, null, null, null };
                Guardar(v.Capturar(Ventana.Tocar, solo, 0, registro, 1.5f, -1, true), carpeta, "star-power.png");
                Guardar(v.Capturar(Ventana.Ajustes, solo, 0, registro, 1.5f, -1), carpeta, "ajustes.png");
                Guardar(v.Capturar(Ventana.Tocar, nadie, 0, registro, 1.5f, -1), carpeta, "inicio.png");

                Guardar(v.Capturar(Ventana.Conexion, nadie, 0, registro, 1.5f, -1), carpeta, "agregar.png");
                Guardar(v.Capturar(Ventana.Conexion, nadie, 0, registro, 1.5f, Guia.Wii), carpeta, "conexion.png");
                Guardar(v.Capturar(Ventana.Conexion, new Estado[] { tocando, null, null, null }, 0, registro, 1.5f, Guia.Wii), carpeta, "listo.png");
                Guardar(v.Capturar(Ventana.Conexion, nadie, 0, registro, 1.5f, Guia.PlayStation), carpeta, "agregar-playstation.png");
                Guardar(v.Capturar(Ventana.Conexion, nadie, 0, registro, 1.5f, Guia.Xbox360), carpeta, "agregar-xbox360.png");
                Guardar(v.Capturar(Ventana.Conexion, nadie, 0, registro, 1.5f, Guia.XboxOne), carpeta, "agregar-xboxone.png");
                Guardar(v.Capturar(Ventana.Probar, banda, 0, registro, 1.5f, -1), carpeta, "probar.png");
                Guardar(v.Capturar(Ventana.Probar, nadie, 0, registro, 1.5f, -1), carpeta, "probar-vacio.png");
                Guardar(v.CapturarReporte(banda, registro, 1.5f), carpeta, "reporte.png");
                Guardar(v.Capturar(Ventana.Jugar, banda, 0, registro, 1.5f, -1), carpeta, "jugar.png");
                Guardar(v.Capturar(Ventana.Teclas, banda, 0, registro, 1.5f, -1), carpeta, "teclas.png");
                Guardar(v.Capturar(Ventana.Controladores, banda, 0, registro, 1.5f, -1), carpeta, "drivers.png");
            }
        }

        public static Estado Ejemplo(Instrumento tipo, int pila)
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
