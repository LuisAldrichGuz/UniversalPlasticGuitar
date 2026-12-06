// Instalador de un clic de Universal Plastic Guitar. La app va dentro, como un zip incrustado.
// Se instala solo para el usuario actual, sin permisos de administrador.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Instalar Universal Plastic Guitar")]
[assembly: AssemblyProduct("Universal Plastic Guitar")]
[assembly: AssemblyCopyright("MIT")]
[assembly: AssemblyVersion("2.0.0.0")]

namespace InstaladorUPG
{
    static class Programa
    {
        public static readonly bool Ingles = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "es";
        public static string T(string es, string en) { return Ingles ? en : es; }

        [DllImport("user32.dll")]
        static extern bool SetProcessDPIAware();

        [STAThread]
        static int Main(string[] args)
        {
            // Instalar.exe --extraer carpeta : solo saca los archivos, sin accesos directos ni registro
            if (args.Length == 2 && args[0] == "--extraer")
            {
                try { Instalacion.Extraer(args[1]); return 0; }
                catch (Exception) { return 1; }
            }
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            // Instalar.exe --captura imagen.png : foto de la ventana para la documentación
            if (args.Length == 2 && args[0] == "--captura") { using (Ventana v = new Ventana()) v.Capturar(args[1]); return 0; }
            Application.Run(new Ventana());
            return 0;
        }
    }

    static class Instalacion
    {
        public const string Version = "2.0";
        const string Nombre = "Universal Plastic Guitar";
        const string Exe = "UniversalPlasticGuitar.exe";
        const string Clave = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\UniversalPlasticGuitar";

        public static string Destino
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", Nombre); }
        }

        public static string Programa_ { get { return Path.Combine(Destino, Exe); } }

        public static bool Abierta() { return Process.GetProcessesByName("UniversalPlasticGuitar").Length > 0; }

        public static void Extraer(string carpeta)
        {
            string raiz = Path.GetFullPath(carpeta).TrimEnd('\\') + "\\";
            Directory.CreateDirectory(raiz);
            List<string> escritos = new List<string>();
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("paquete"))
            using (ZipArchive zip = new ZipArchive(s, ZipArchiveMode.Read))
                foreach (ZipArchiveEntry entrada in zip.Entries)
                {
                    string relativa = entrada.FullName.Replace('/', '\\');
                    if (relativa.EndsWith("\\")) continue;
                    string destino = Path.GetFullPath(raiz + relativa);
                    if (!destino.StartsWith(raiz, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException(relativa);
                    Directory.CreateDirectory(Path.GetDirectoryName(destino));
                    using (Stream origen = entrada.Open())
                    using (FileStream salida = File.Create(destino))
                        origen.CopyTo(salida);
                    escritos.Add(relativa);
                }
            File.WriteAllLines(raiz + "instalado.txt", escritos.ToArray()); // lo usa el desinstalador
        }

        public static void Instalar(bool escritorio)
        {
            Extraer(Destino);
            Acceso(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Nombre + ".lnk"));
            if (escritorio) Acceso(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Nombre + ".lnk"));
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Clave))
            {
                k.SetValue("DisplayName", Nombre);
                k.SetValue("DisplayVersion", Version);
                k.SetValue("Publisher", Nombre);
                k.SetValue("DisplayIcon", Programa_);
                k.SetValue("InstallLocation", Destino);
                k.SetValue("UninstallString", "\"" + Programa_ + "\" --desinstalar");
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
        }

        static void Acceso(string lnk)
        {
            Type tipo = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(tipo);
            object a = tipo.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnk });
            Poner(a, "TargetPath", Programa_);
            Poner(a, "WorkingDirectory", Destino);
            Poner(a, "IconLocation", Programa_ + ",0");
            a.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, a, null);
        }

        static void Poner(object o, string propiedad, object valor)
        {
            o.GetType().InvokeMember(propiedad, BindingFlags.SetProperty, null, o, new object[] { valor });
        }
    }

    class Ventana : Form
    {
        const int Ancho = 520, Alto = 380;
        static readonly Color Fondo = Color.FromArgb(11, 9, 10), Panel = Color.FromArgb(34, 39, 44), Marca = Color.FromArgb(200, 16, 46);
        static readonly Color Texto = Color.FromArgb(249, 249, 249), Tenue = Color.FromArgb(134, 140, 147), Bien = Color.FromArgb(61, 203, 122);

        readonly float escala;
        readonly Image logo;
        readonly System.Windows.Forms.Timer reloj = new System.Windows.Forms.Timer();
        bool escritorio = true;
        volatile int estado; // 0 por instalar, 1 instalando, 2 listo, 3 falló
        string error = "";
        PointF raton;
        float avance;

        RectangleF Cerrar { get { return new RectangleF(Ancho - 46, 0, 46, 32); } }
        RectangleF Principal { get { return new RectangleF(90, 268, 340, 52); } }
        RectangleF Casilla { get { return new RectangleF(130, 224, 260, 28); } }

        public Ventana()
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) escala = g.DpiX / 96f;
            Text = "Universal Plastic Guitar";
            FormBorderStyle = FormBorderStyle.None;
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size((int)(Ancho * escala), (int)(Alto * escala));
            BackColor = Fondo;
            DoubleBuffered = true;
            try { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch (ArgumentException) { }
            Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("logo");
            if (s != null) logo = Image.FromStream(s);
            reloj.Interval = 20;
            reloj.Tick += delegate
            {
                if (estado == 1) avance = (avance + 0.012f) % 1;
                Invalidate();
            };
            reloj.Start();
        }

        // sin barra de título: la ventana se arrastra desde cualquier parte que no sea un botón
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg != 0x84 || m.Result.ToInt64() != 1) return;
            long lp = m.LParam.ToInt64();
            Point p = PointToClient(new Point((short)(lp & 0xFFFF), (short)((lp >> 16) & 0xFFFF)));
            PointF l = new PointF(p.X / escala, p.Y / escala);
            if (!Cerrar.Contains(l) && !Principal.Contains(l) && !Casilla.Contains(l)) m.Result = (IntPtr)2;
        }

        protected override CreateParams CreateParams
        {
            get { CreateParams c = base.CreateParams; c.ClassStyle |= 0x20000; return c; } // sombra
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            raton = new PointF(e.X / escala, e.Y / escala);
            Cursor = Cerrar.Contains(raton) || Principal.Contains(raton) || Casilla.Contains(raton) ? Cursors.Hand : Cursors.Default;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            PointF p = new PointF(e.X / escala, e.Y / escala);
            if (Cerrar.Contains(p)) { if (estado != 1) Close(); return; }
            if (estado == 0 && Casilla.Contains(p)) { escritorio = !escritorio; return; }
            if (!Principal.Contains(p) || estado == 1) return;
            if (estado == 2)
            {
                Process.Start(new ProcessStartInfo(Instalacion.Programa_) { WorkingDirectory = Instalacion.Destino, UseShellExecute = true });
                Close();
                return;
            }
            if (Instalacion.Abierta())
            {
                error = Programa.T("Cierra la app (revisa junto al reloj) y vuelve a intentar.", "Close the app (check next to the clock) and try again.");
                estado = 3;
                return;
            }
            estado = 1;
            bool poner = escritorio;
            Thread t = new Thread(delegate()
            {
                try { Instalacion.Instalar(poner); estado = 2; }
                catch (Exception ex) { error = ex.Message; estado = 3; }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
        }

        public void Capturar(string archivo)
        {
            using (Bitmap bmp = new Bitmap(Ancho * 2, Alto * 2))
            {
                using (Graphics g = Graphics.FromImage(bmp)) Pintar(g, 2);
                bmp.Save(archivo);
            }
        }

        protected override void OnPaint(PaintEventArgs a) { Pintar(a.Graphics, escala); }

        void Pintar(Graphics g, float factor)
        {
            g.Clear(Fondo);
            g.ScaleTransform(factor, factor);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            using (Pen p = new Pen(Color.FromArgb(43, 49, 55))) g.DrawRectangle(p, 0, 0, Ancho - 1, Alto - 1);

            if (logo != null) g.DrawImage(logo, new RectangleF(Ancho / 2 - 42, 36, 84, 84));
            Escribir(g, "Universal Plastic Guitar", 26, true, Texto, new RectangleF(0, 130, Ancho, 36));
            Escribir(g, Programa.T("Versión ", "Version ") + Instalacion.Version + Programa.T(" · sin permisos de administrador", " · no administrator rights needed"),
                     13, false, Tenue, new RectangleF(0, 168, Ancho, 22));

            if (Cerrar.Contains(raton)) using (SolidBrush b = new SolidBrush(Marca)) g.FillRectangle(b, Cerrar);
            using (Pen p = new Pen(Texto, 1.4f))
            {
                float x = Cerrar.X + 23, y = 16;
                g.DrawLine(p, x - 5, y - 5, x + 5, y + 5);
                g.DrawLine(p, x - 5, y + 5, x + 5, y - 5);
            }

            if (estado == 0)
            {
                string rotulo = Programa.T("Acceso directo en el escritorio", "Desktop shortcut");
                float ancho;
                using (Font f = new Font("Segoe UI", 13, FontStyle.Regular, GraphicsUnit.Pixel)) ancho = g.MeasureString(rotulo, f).Width;
                // casilla y texto centrados juntos
                RectangleF c = new RectangleF((Ancho - (26 + ancho)) / 2, Casilla.Y + 5, 18, 18);
                Redondo(g, c, 4, escritorio ? Marca : Panel);
                if (escritorio) using (Pen p = new Pen(Color.White, 2.2f)) g.DrawLines(p, new PointF[] { new PointF(c.X + 4, c.Y + 9), new PointF(c.X + 8, c.Y + 13), new PointF(c.X + 14, c.Y + 5) });
                Escribir(g, rotulo, 13, false, Texto, new RectangleF(c.Right + 8, Casilla.Y, ancho + 4, 28));
            }
            else if (estado == 2) Escribir(g, Programa.T("¡Instalada!", "Installed!"), 17, true, Bien, new RectangleF(0, 220, Ancho, 30));
            else if (estado == 3) Escribir(g, error, 12, false, Color.FromArgb(255, 107, 107), new RectangleF(16, 220, Ancho - 32, 30));

            bool encima = Principal.Contains(raton);
            Redondo(g, Principal, 10, estado == 1 ? Panel : encima ? Color.FromArgb(226, 36, 66) : Marca);
            if (estado == 1) Redondo(g, new RectangleF(Principal.X + 12 + 220 * avance, Principal.Bottom - 8, 96, 4), 2, Color.White);
            Escribir(g, estado == 0 ? Programa.T("Instalar", "Install") : estado == 1 ? Programa.T("Instalando...", "Installing...")
                      : estado == 2 ? Programa.T("Abrir la app", "Open the app") : Programa.T("Reintentar", "Try again"), 18, true, Color.White, Principal);
            Escribir(g, Programa.T("Incluye los instaladores de ViGEmBus y RB4InstrumentMapper.", "Includes the ViGEmBus and RB4InstrumentMapper installers."),
                     11, false, Tenue, new RectangleF(0, 338, Ancho, 20));
        }

        static void Redondo(Graphics g, RectangleF r, float radio, Color c)
        {
            float d = radio * 2;
            using (GraphicsPath p = new GraphicsPath())
            using (SolidBrush b = new SolidBrush(c))
            {
                p.AddArc(r.X, r.Y, d, d, 180, 90);
                p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
                p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
                p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
                p.CloseFigure();
                g.FillPath(b, p);
            }
        }

        static void Escribir(Graphics g, string s, float tam, bool fuerte, Color c, RectangleF r)
        {
            using (Font f = new Font(fuerte ? "Segoe UI Semibold" : "Segoe UI", tam, FontStyle.Regular, GraphicsUnit.Pixel))
            using (SolidBrush b = new SolidBrush(c))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = sf.LineAlignment = StringAlignment.Center;
                g.DrawString(s, f, b, r, sf);
            }
        }
    }
}
