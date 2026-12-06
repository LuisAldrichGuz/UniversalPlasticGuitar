using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace UniversalPlasticGuitar
{
    // Dónde están instalados Clone Hero y YARG
    static class Juegos
    {
        public static volatile string CloneHero, Yarg; // ruta encontrada, o null
        public static volatile bool Buscando;
        public static volatile int Marca;              // cambia cada vez que hay un resultado nuevo

        static string Carpeta(Environment.SpecialFolder f) { return Environment.GetFolderPath(f); }

        public static void DeEjemplo()
        {
            CloneHero = @"C:\Games\Clone Hero\Clone Hero.exe";
            Yarg = null;
            Buscando = false;
        }

        // en segundo plano: lo guardado, el juego abierto, los accesos directos y las carpetas usuales
        public static void Buscar(Config config)
        {
            if (Buscando) return;
            Buscando = true;
            string guardadaCH = config.RutaCloneHero, guardadaYarg = config.RutaYarg;
            Thread t = new Thread(delegate()
            {
                try
                {
                    List<string> accesos = Accesos();
                    string documentos = Carpeta(Environment.SpecialFolder.MyDocuments);
                    string programas = Carpeta(Environment.SpecialFolder.ProgramFiles);
                    string locales = Path.Combine(Carpeta(Environment.SpecialFolder.LocalApplicationData), "Programs");
                    CloneHero = Primero(guardadaCH, Abierto("Clone Hero"), accesos, new string[] { "Clone Hero.exe", "ch_launcher.exe" },
                        Path.Combine(documentos, @"My Games\CloneHero\Clone Hero\Clone Hero.exe"),
                        Path.Combine(programas, @"Clone Hero\Clone Hero.exe"),
                        Path.Combine(programas, @"Clone Hero Launcher\ch_launcher.exe"),
                        Path.Combine(locales, @"Clone Hero\Clone Hero.exe"));
                    Yarg = Primero(guardadaYarg, Abierto("YARG"), accesos, new string[] { "YARG.exe", "YARC Launcher.exe" },
                        Path.Combine(programas, @"YARC Launcher\YARC Launcher.exe"),
                        Path.Combine(locales, @"YARC Launcher\YARC Launcher.exe"));
                }
                catch (Exception) { }
                finally { Buscando = false; Marca++; }
            });
            t.IsBackground = true;
            t.SetApartmentState(ApartmentState.STA); // para leer los accesos directos
            t.Start();
        }

        static string Primero(string guardada, string abierta, List<string> accesos, string[] nombres, params string[] usuales)
        {
            if (Existe(guardada)) return guardada;
            if (Existe(abierta)) return abierta;
            // el juego antes que su lanzador: por eso se recorren los nombres en orden
            foreach (string nombre in nombres)
            {
                foreach (string a in accesos) if (EsDe(a, nombre) && Existe(a)) return a;
                foreach (string u in usuales) if (EsDe(u, nombre) && Existe(u)) return u;
            }
            return null;
        }

        static bool EsDe(string ruta, string nombre) { return ruta.EndsWith("\\" + nombre, StringComparison.OrdinalIgnoreCase); }

        static bool Existe(string ruta) { return !string.IsNullOrEmpty(ruta) && File.Exists(ruta); }

        static string Abierto(string proceso)
        {
            foreach (Process p in Process.GetProcessesByName(proceso))
                try { return p.MainModule.FileName; }
                catch (Exception) { }
            return null;
        }

        // destinos de los accesos directos del escritorio y del menú Inicio que mencionan los juegos
        static List<string> Accesos()
        {
            List<string> res = new List<string>();
            Type tipo = Type.GetTypeFromProgID("WScript.Shell");
            if (tipo == null) return res;
            object shell = Activator.CreateInstance(tipo);
            Environment.SpecialFolder[] lugares =
            {
                Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.CommonDesktopDirectory,
                Environment.SpecialFolder.Programs, Environment.SpecialFolder.CommonPrograms
            };
            foreach (Environment.SpecialFolder lugar in lugares)
                foreach (string lnk in Enlaces(Carpeta(lugar), 2))
                {
                    string n = Path.GetFileNameWithoutExtension(lnk);
                    if (n.IndexOf("Clone Hero", StringComparison.OrdinalIgnoreCase) < 0 && n.IndexOf("YAR", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    try
                    {
                        object acceso = tipo.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnk });
                        string destino = acceso.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, acceso, null) as string;
                        if (!string.IsNullOrEmpty(destino)) res.Add(destino);
                    }
                    catch (Exception) { }
                }
            return res;
        }

        static IEnumerable<string> Enlaces(string carpeta, int hondo)
        {
            List<string> res = new List<string>();
            try
            {
                if (!Directory.Exists(carpeta)) return res;
                res.AddRange(Directory.GetFiles(carpeta, "*.lnk"));
                if (hondo > 0) foreach (string sub in Directory.GetDirectories(carpeta)) res.AddRange(Enlaces(sub, hondo - 1));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return res;
        }
    }

    // Sección "Jugar": revisa instrumento, driver y juego, y lo abre
    partial class Ventana
    {
        void PaginaJugar(Graphics g)
        {
            int conectados = Conectados();
            // el driver hace falta si alguien usará mando virtual
            int conMando = 0;
            bool convierte = false;
            for (int i = 0; i < Gestor.Maximo; i++)
            {
                if (De(i) == null) continue;
                Dispositivo d = demo ? null : gestor.En(i + 1);
                if (d != null && !d.EnviaAlJuego) continue;
                convierte = true;
                if (config.Xbox || i > 0) conMando++;
            }
            bool necesita = config.Xbox || conMando > 0;
            bool driver = !necesita || HayViGEm;
            bool juego = Juegos.CloneHero != null || Juegos.Yarg != null;
            int faltan = (conectados > 0 ? 0 : 1) + (driver ? 0 : 1) + (juego ? 0 : 1);

            RectangleF cabeza = new RectangleF(232, 84, 784, 104);
            Tarjeta(g, cabeza, null);
            Color c = faltan == 0 ? Tema.Bien : Tema.Aviso;
            if (faltan == 0)
            {
                anim.Mantener();
                float p = anim.Activo ? anim.Segundos % 1.8f / 1.8f : 0.5f;
                Tema.Aro(g, 292, 136, 28 + 18 * p, Color.FromArgb((int)(150 * (1 - p)), c), 2);
                Palomita(g, 292, 136, 28, c);
            }
            else
            {
                Tema.Circulo(g, 292, 136, 28, Color.FromArgb(46, c));
                Tema.Titulo(g, faltan.ToString(), 26, c, new RectangleF(264, 119, 56, 34), StringAlignment.Center);
            }
            Tema.Titulo(g, faltan == 0 ? L.T("¡Listo para jugar!", "Ready to play!") : faltan == 1 ? L.T("Falta una cosa", "One thing is missing")
                          : L.T("Faltan " + faltan + " cosas", faltan + " things are missing"), 26, Tema.Texto, new RectangleF(344, 118, 650, 36), StringAlignment.Near);

            // instrumento, driver y juegos: una ficha cada uno
            RectangleF boton = Revision(g, 0, conectados > 0 ? 0 : 1, "Guitarra", conectados + "/" + Gestor.Maximo,
                conectados == 0 ? L.T("Ningún instrumento conectado", "No instrument connected") : conectados == 1 ? L.T("1 instrumento conectado", "1 instrument connected")
                : conectados + L.T(" instrumentos conectados", " instruments connected"));
            BotonIcono(g, boton, conectados == 0 ? "Mas" : "Probar", null, conectados == 0 ? L.T("Agregar", "Add") : L.T("Probar", "Test"), conectados == 0, false,
                       delegate { if (Conectados() == 0) AbrirAsistente(); else IrA(Probar); });

            boton = Revision(g, 1, driver ? (necesita ? 0 : 2) : 1, "Driver", "Driver",
                !necesita ? (convierte ? L.T("No hace falta: el jugador 1 usa teclado", "Not needed: player 1 uses the keyboard")
                                       : L.T("No hace falta para lo que tienes conectado", "Not needed for what is connected"))
                : HayViGEm ? L.T("ViGEmBus instalado", "ViGEmBus installed") : L.T("Falta ViGEmBus para el mando virtual", "ViGEmBus is missing for the virtual gamepad"));
            if (!driver) BotonIcono(g, boton, "Descargar", null, L.T("Instalar ViGEmBus", "Install ViGEmBus"), true, false,
                                    delegate { IrA(Controladores); InstalarDriver(Drivers.ViGEm); });

            FilaJuego(g, 2, "Clone Hero", Juegos.CloneHero, Descargas.CloneHero, true);
            FilaJuego(g, 3, "YARG", Juegos.Yarg, Descargas.Yarg, false);

            Tarjeta(g, new RectangleF(232, 542, 784, 198), null);
            RectangleF salida = new RectangleF(255, 563, 300, 36);
            Segmentos(g, salida, new string[] { "J1", L.T("Todos", "All") }, 14, config.Xbox ? 1 : 0, delegate(int n) { PonerSalida(n == 1); },
                      new string[] { "Teclado", "Mando" });
            Ayuda(salida, !config.Xbox ? L.T("El jugador 1 escribe como teclado, solo con el juego al frente. Para YARG usa «Todos».", "Player 1 types as a keyboard, only with the game in front. For YARG use “All”.")
                                       : L.T("Todos usan mando virtual: asígnalo en el juego si no lo toma solo.", "All use a virtual gamepad: bind it in the game if it is not picked up."));
            BotonIcono(g, new RectangleF(940, 563, 56, 36), "Buscar", null, L.T("Buscar los juegos otra vez", "Search for the games again"), false, Juegos.Buscando,
                       delegate { Juegos.Buscar(config); });
            BotonJuego(g, new RectangleF(252, 624, 366, 90), "Clone Hero", Juegos.CloneHero, faltan == 0);
            BotonJuego(g, new RectangleF(630, 624, 366, 90), "YARG", Juegos.Yarg, faltan == 0);
        }

        // una de las cuatro revisiones. estado: 0 bien, 1 falta, 2 no hace falta. Devuelve el lugar de su botón
        RectangleF Revision(Graphics g, int i, int estado, string icono, string titulo, string ayuda)
        {
            RectangleF r = new RectangleF(232 + i * 198.67f, 200, 188, 330);
            Tarjeta(g, r, null);
            float x = r.X + r.Width / 2;
            Iconos.Dibujar(g, icono, x, r.Y + 68, 72, estado == 2 ? Tema.Tenue : Tema.Texto);
            Tema.Titulo(g, titulo, 17, Tema.Texto, new RectangleF(r.X, r.Y + 126, r.Width, 28), StringAlignment.Center);
            if (estado == 0) Palomita(g, x, r.Y + 202, 28, Tema.Bien);
            else if (estado == 1)
            {
                Tema.Circulo(g, x, r.Y + 202, 28, Color.FromArgb(46, Tema.Aviso));
                Tema.Titulo(g, "!", 30, Tema.Aviso, new RectangleF(x - 30, r.Y + 182, 60, 40), StringAlignment.Center);
            }
            else
            {
                Tema.Circulo(g, x, r.Y + 202, 28, Tema.Control);
                Tema.Redonda(g, new RectangleF(x - 12, r.Y + 200, 24, 5), 2.5f, Tema.Tenue);
            }
            Ayuda(new RectangleF(r.X, r.Y, r.Width, 244), ayuda);
            return new RectangleF(r.X + 14, r.Y + 262, r.Width - 28, 50);
        }

        void FilaJuego(Graphics g, int i, string nombre, string ruta, string pagina_, bool cloneHero)
        {
            // basta con tener uno de los dos juegos
            bool otro = (cloneHero ? Juegos.Yarg : Juegos.CloneHero) != null;
            string detalle = ruta != null ? Acortar(ruta, 62) : Juegos.Buscando ? L.T("Buscando...", "Searching...")
                           : otro ? L.T("No lo encontré (es opcional)", "Not found (optional)") : L.T("No lo encontré en esta PC", "Not found on this PC");
            RectangleF b = Revision(g, i, ruta != null ? 0 : otro ? 2 : 1, "Mando", nombre, detalle);
            if (ruta != null)
                BotonIcono(g, b, "Carpeta", null, L.T("Elegir otro programa", "Choose another program"), false, false, delegate { ElegirJuego(cloneHero); });
            else
            {
                BotonIcono(g, new RectangleF(b.X, b.Y, 76, b.Height), "Carpeta", null, L.T("Buscarlo en mi PC", "Find it on my PC"), false, false, delegate { ElegirJuego(cloneHero); });
                BotonIcono(g, new RectangleF(b.Right - 76, b.Y, 76, b.Height), "Descargar", null, L.T("Descargarlo de su página oficial", "Download it from its official site"),
                           !otro, false, delegate { Abrir(pagina_); });
            }
        }

        static string Acortar(string s, int largo)
        {
            return s.Length <= largo ? s : s.Substring(0, 3) + "..." + s.Substring(s.Length - largo + 6);
        }

        void BotonJuego(Graphics g, RectangleF r, string nombre, string ruta, bool listo)
        {
            if (ruta == null)
            {
                Tema.Redonda(g, r, 10, Tema.Fondo);
                Tema.Contorno(g, r, 10, Tema.Linea, 1);
                IconoTexto(g, r, "Cerrar", nombre, 19, 26, Tema.Tenue);
                Ayuda(r, nombre + L.T(" no encontrado", " not found"));
                return;
            }
            BotonIcono(g, r, "Jugar", nombre, L.T("Abrir ", "Open ") + nombre, listo, false, delegate { AbrirJuego(ruta, nombre); });
        }

        void AbrirJuego(string ruta, string nombre)
        {
            if (demo) return;
            try
            {
                ProcessStartInfo p = new ProcessStartInfo(ruta);
                p.WorkingDirectory = Path.GetDirectoryName(ruta);
                p.UseShellExecute = true;
                Process.Start(p);
                Log(L.T("Abriendo " + nombre + "...", "Opening " + nombre + "..."));
                WindowState = FormWindowState.Minimized;
            }
            catch (Exception ex) { Log(L.T("No pude abrir " + nombre + ": ", "Could not open " + nombre + ": ") + ex.Message); }
        }

        void ElegirJuego(bool cloneHero)
        {
            if (demo) return;
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Title = cloneHero ? L.T("Busca Clone Hero.exe", "Find Clone Hero.exe") : L.T("Busca YARG.exe o su lanzador", "Find YARG.exe or its launcher");
                d.Filter = L.T("Programas (*.exe)|*.exe", "Programs (*.exe)|*.exe");
                if (d.ShowDialog(this) != DialogResult.OK) return;
                if (cloneHero) { config.RutaCloneHero = d.FileName; Juegos.CloneHero = d.FileName; }
                else { config.RutaYarg = d.FileName; Juegos.Yarg = d.FileName; }
                Juegos.Marca++;
                config.Guardar();
            }
        }
    }
}
