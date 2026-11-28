using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace WiiGuitarLAGG
{
    // Ventana y navegación. Toda la interfaz se dibuja a mano sobre un lienzo lógico de 1040 x 760
    // que se ajusta al tamaño de la ventana. Cada pestaña se dibuja en Paginas.cs.
    partial class Ventana : Form
    {
        public const int Ancho = 1040, Alto = 760;
        public const int Tocar = 0, Conexion = 1, Teclas = 2, Ajustes = 3;

        class Zona { public RectangleF R; public Action Accion; }

        readonly List<Zona> zonas = new List<Zona>();
        readonly Queue<string> pendientes = new Queue<string>();
        readonly List<string> mensajes = new List<string>();
        readonly Config config;
        readonly Gestor gestor;
        readonly Animador anim;
        readonly bool demo;
        Estado[] ejemplos;   // solo para las capturas
        int pagina;          // pestaña visible
        int direccionPagina = 1;
        int elegido;         // jugador que se está viendo (0..3)
        float whammyVisto;   // whammy suavizado para la animación
        readonly bool[] verBateria = new bool[4]; // qué instrumento mostrar en un puesto libre
        static readonly Estado Vacio = new Estado();
        readonly System.Windows.Forms.Timer reloj = new System.Windows.Forms.Timer();
        readonly Stopwatch ultimoDibujo = Stopwatch.StartNew();
        NotifyIcon bandeja;
        float escala = 1f;
        PointF margen;       // para centrar el lienzo cuando la ventana tiene otra proporción
        PointF raton = new PointF(-1, -1);
        bool arrastrando;
        int editando = -1;
        volatile bool enlazando, cerrando;
        string firma = "";
        readonly bool[] antesNotas = new bool[7];
        readonly bool[] antesConectado = new bool[4];
        int vistaAntes = -1, direccion = 1;
        string ultimoMensaje = "";

        public Ventana(bool modoDemo)
        {
            demo = modoDemo;
            config = demo ? new Config() : Config.Cargar();
            anim = new Animador(!demo);
            gestor = new Gestor(new Teclado(config.Teclas), Log);
            gestor.SoloXbox = config.Xbox;
            gestor.MandoEstandar = config.Estandar;
            gestor.InclinarActivo = config.Inclinar;
            gestor.Umbral = config.Umbral;
            gestor.MinutosSinUso = config.Apagado;

            Text = "WiiGuitar LAGG";
            BackColor = Tema.Fondo;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.Sizable;
            StartPosition = FormStartPosition.CenterScreen;
            DoubleBuffered = true;
            ResizeRedraw = true;
            try { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch (ArgumentException) { }

            AjustarTamanoInicial();

            reloj.Interval = 16;
            reloj.Tick += delegate { Refrescar(); };
        }

        // tamaño guardado o, la primera vez, uno que quepa cómodo en la pantalla
        void AjustarTamanoInicial()
        {
            float dpi;
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) dpi = g.DpiX / 96f;
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            float auto = Math.Min(Math.Max(dpi, 1.1f), Math.Min(area.Height * 0.85f / Alto, area.Width * 0.9f / Ancho));
            int w = config.VentanaAncho > 0 ? config.VentanaAncho : (int)(Ancho * auto);
            int h = config.VentanaAlto > 0 ? config.VentanaAlto : (int)(Alto * auto);
            Size marco = SizeFromClientSize(Size.Empty);
            MinimumSize = SizeFromClientSize(new Size(Ancho * 45 / 100, Alto * 45 / 100));
            ClientSize = new Size(Math.Min(w, area.Width - marco.Width), Math.Min(h, area.Height - marco.Height));
            if (config.Maximizada) WindowState = FormWindowState.Maximized;
            CalcularEscala();
        }

        void CalcularEscala()
        {
            escala = Math.Max(0.1f, Math.Min(ClientSize.Width / (float)Ancho, ClientSize.Height / (float)Alto));
            margen = new PointF((ClientSize.Width - Ancho * escala) / 2, (ClientSize.Height - Alto * escala) / 2);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (demo) return;
            bandeja = new NotifyIcon();
            bandeja.Icon = Icon ?? SystemIcons.Application;
            bandeja.Text = "WiiGuitar LAGG";
            bandeja.DoubleClick += delegate { Mostrar(); };
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("Abrir", null, delegate { Mostrar(); });
            menu.Items.Add("Apagar controles", null, delegate { gestor.ApagarTodos(); });
            menu.Items.Add("Salir", null, delegate { Close(); });
            bandeja.ContextMenuStrip = menu;

            try
            {
                Directory.CreateDirectory(Config.Carpeta);
                File.WriteAllText(ArchivoLog, "");
            }
            catch (IOException) { }

            gestor.Iniciar();
            anim.Disparar("intro");
            reloj.Start();
            Log(config.Xbox ? "Listo. Todos los jugadores usan mando Xbox virtual."
                            : "Listo. Jugador 1: teclado. Jugadores 2 a 4: mando virtual.");
            Log("Los controles ya enlazados se conectan solos. Para agregar uno, ve a Conexión y pulsa Enlazar.");
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (demo) return;
            cerrando = true;
            reloj.Stop();
            Rectangle normal = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            Size marco = SizeFromClientSize(Size.Empty);
            config.VentanaAncho = Math.Max(0, normal.Width - marco.Width);
            config.VentanaAlto = Math.Max(0, normal.Height - marco.Height);
            config.Maximizada = WindowState == FormWindowState.Maximized;
            config.Guardar();
            gestor.Detener();
            if (bandeja != null) bandeja.Dispose();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState != FormWindowState.Minimized) CalcularEscala();
            if (config != null && bandeja != null && config.Bandeja && WindowState == FormWindowState.Minimized)
            {
                bandeja.Visible = true;
                Hide();
            }
            Invalidate();
        }

        void Mostrar()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
            bandeja.Visible = false;
        }

        static string ArchivoLog { get { return Path.Combine(Config.Carpeta, "registro.txt"); } }

        void Log(string s)
        {
            lock (pendientes) pendientes.Enqueue(DateTime.Now.ToString("HH:mm:ss") + "   " + s);
        }

        void Vaciar()
        {
            lock (pendientes)
            {
                while (pendientes.Count > 0)
                {
                    string m = pendientes.Dequeue();
                    mensajes.Add(m);
                    if (mensajes.Count > 80) mensajes.RemoveAt(0);
                    if (!demo) try { File.AppendAllText(ArchivoLog, m + Environment.NewLine); } catch (IOException) { }
                }
            }
        }

        // estado del jugador i (0..3), o null si el puesto está libre
        Estado De(int i)
        {
            if (ejemplos != null) return ejemplos[i];
            Dispositivo d = gestor.En(i + 1);
            return d == null ? null : d.E;
        }

        Dispositivo Elegido() { return demo ? null : gestor.En(elegido + 1); }

        // solo se vuelve a dibujar cuando algo cambió o hay una animación en marcha
        void Refrescar()
        {
            Vaciar();
            if (De(elegido) == null)
                for (int i = 0; i < Gestor.Maximo; i++) if (De(i) != null) { elegido = i; break; }

            Estado actual = De(elegido);
            float meta = actual == null ? 0 : actual.Whammy;
            whammyVisto += (meta - whammyVisto) * 0.32f;
            if (Math.Abs(meta - whammyVisto) < 0.7f) whammyVisto = meta;

            DetectarGolpes(actual ?? Vacio);
            for (int i = 0; i < Gestor.Maximo; i++)
            {
                bool si = De(i) != null;
                if (si && !antesConectado[i]) anim.Disparar("conecta" + i);
                antesConectado[i] = si;
            }
            string ultimo = mensajes.Count > 0 ? mensajes[mensajes.Count - 1] : "";
            if (ultimo != ultimoMensaje) { ultimoMensaje = ultimo; anim.Disparar("mensaje"); }

            if (!Visible || WindowState == FormWindowState.Minimized) return;
            // en segundo plano (jugando) se dibuja poco, para no quitarle potencia al juego
            if (!ContainsFocus && ultimoDibujo.ElapsedMilliseconds < 100) return;

            StringBuilder s = new StringBuilder();
            s.Append(pagina).Append(elegido).Append(enlazando).Append((int)whammyVisto).Append(ultimo);
            for (int i = 0; i < Gestor.Maximo; i++)
            {
                Estado e = De(i);
                if (e == null) { s.Append('-'); continue; }
                s.Append(e.Tipo).Append(e.Bateria);
                if (i != elegido) continue;
                s.Append(e.Brilla(0, e.Verde)).Append(e.Brilla(1, e.Rojo)).Append(e.Brilla(2, e.Amarillo))
                 .Append(e.Brilla(3, e.Azul)).Append(e.Brilla(4, e.Naranja)).Append(e.Brilla(5, e.Pedal))
                 .Append(e.Arriba).Append(e.Abajo).Append(e.Mas).Append(e.Menos).Append(e.Inclinada)
                 .Append(e.StickX).Append(',').Append(e.StickY).Append(',').Append(e.Inclinacion);
            }
            bool cambio = s.ToString() != firma;
            firma = s.ToString();
            if (cambio || anim.Moviendo) { ultimoDibujo.Restart(); Invalidate(); }
        }

        // cada pulsación nueva lanza su destello; al rasguear estallan los trastes que estén presionados
        void DetectarGolpes(Estado e)
        {
            bool[] ahora =
            {
                e.Brilla(0, e.Verde), e.Brilla(1, e.Rojo), e.Brilla(2, e.Amarillo), e.Brilla(3, e.Azul),
                e.Brilla(4, e.Naranja), e.Brilla(5, e.Pedal), e.Arriba || e.Abajo
            };
            for (int i = 0; i < ahora.Length; i++)
            {
                if (ahora[i] && !antesNotas[i] && pagina == Tocar)
                {
                    anim.Disparar("nota" + i);
                    if (i == 6) for (int k = 0; k < 5; k++) if (ahora[k]) anim.Disparar("nota" + k);
                }
                antesNotas[i] = ahora[i];
            }
        }

        // ---------- acciones ----------
        void IrA(int nueva)
        {
            if (nueva == pagina) return;
            direccionPagina = nueva > pagina ? 1 : -1;
            pagina = nueva;
            editando = -1;
            arrastrando = false;
            anim.Disparar("pagina");
        }

        void Enlazar()
        {
            IrA(Conexion); // para ver la consola mientras se enlaza
            if (enlazando) return;
            if (gestor.Conectados >= Gestor.Maximo) { Log("Ya hay 4 controles: es el máximo de Clone Hero."); return; }
            enlazando = true;
            Thread t = new Thread(delegate()
            {
                try
                {
                    Bluetooth.Enlazar(Log, delegate { return gestor.Conectados; }, delegate { return cerrando; },
                                      delegate(bool si) { gestor.Pausado = si; });
                }
                catch (Exception ex) { Log("Error al enlazar: " + ex.Message); }
                finally { enlazando = false; }
            });
            t.IsBackground = true;
            t.Start();
        }

        // borra todos los enlaces guardados en Windows, para empezar desde cero
        void BorrarEnlaces()
        {
            if (enlazando) { Log("Espera a que termine la búsqueda."); return; }
            enlazando = true;
            Log("Borrando enlaces...");
            Thread t = new Thread(delegate()
            {
                try
                {
                    int n = Bluetooth.Olvidar(true);
                    Log(n > 0 ? "Borré " + n + " enlace(s). Ahora pulsa Enlazar control y el botón rojo."
                              : "No había enlaces guardados. Pulsa Enlazar control y el botón rojo.");
                }
                catch (Exception ex) { Log("Error al borrar: " + ex.Message); }
                finally { enlazando = false; }
            });
            t.IsBackground = true;
            t.Start();
        }

        void PonerSalida(bool soloXbox)
        {
            config.Xbox = soloXbox;
            gestor.SoloXbox = soloXbox;
            config.Guardar();
        }

        void PonerMando(bool estandar)
        {
            if (config.Estandar == estandar) return;
            config.Estandar = estandar;
            gestor.MandoEstandar = estandar;
            config.Guardar();
            Log(estandar ? "Mando virtual estándar (A B Y X LB): asigna los botones en el juego."
                         : "Mando virtual con el acomodo por defecto de Clone Hero.");
        }

        void PonerJugador(int n)
        {
            Dispositivo d = Elegido();
            if (d == null) { Log("No hay control en ese puesto."); return; }
            gestor.Mover(d, n);
            elegido = n - 1;
        }

        void ConJugador(int i, Action<Dispositivo> accion)
        {
            Dispositivo d = demo ? null : gestor.En(i + 1);
            if (d == null) Log("No hay control en ese puesto.");
            else accion(d);
        }

        void PonerUmbral(float x)
        {
            int v = 8 + (int)Math.Round(Math.Max(0, Math.Min(1, (x - Deslizador.X) / Deslizador.Width)) * 20);
            config.Umbral = v;
            gestor.Umbral = v;
        }

        void CambiarTecla(int i, int codigo)
        {
            gestor.Teclas.Cambiar(i, codigo);
            config.Teclas[i] = codigo;
            config.Guardar();
        }

        protected override bool ProcessCmdKey(ref Message m, Keys keyData)
        {
            if (pagina == Teclas && editando >= 0 && (m.Msg == 0x100 || m.Msg == 0x104))
            {
                if (keyData == Keys.Escape) editando = -1;
                else
                {
                    long lp = m.LParam.ToInt64();
                    int codigo = (int)((lp >> 16) & 0xFF) | (((lp >> 24) & 1) != 0 ? 0x100 : 0);
                    if ((codigo & 0xFF) != 0) { CambiarTecla(editando, codigo); editando = -1; }
                }
                Invalidate();
                return true;
            }
            return base.ProcessCmdKey(ref m, keyData);
        }

        // ---------- ratón ----------
        PointF Logico(Point p) { return new PointF((p.X - margen.X) / escala, (p.Y - margen.Y) / escala); }

        static string Clave(RectangleF r) { return (int)r.X + "_" + (int)r.Y; }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            PointF p = Logico(e.Location);
            if (pagina == Ajustes && RectangleF.Inflate(Deslizador, 10, 6).Contains(p)) { arrastrando = true; PonerUmbral(p.X); Invalidate(); return; }
            for (int i = zonas.Count - 1; i >= 0; i--)
                if (zonas[i].R.Contains(p))
                {
                    anim.Disparar("clic" + Clave(zonas[i].R));
                    zonas[i].Accion();
                    Invalidate();
                    return;
                }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            PointF antes = raton;
            raton = Logico(e.Location);
            if (arrastrando) { PonerUmbral(raton.X); Invalidate(); return; }
            bool mano = pagina == Ajustes && Deslizador.Contains(raton);
            bool cambio = false;
            foreach (Zona z in zonas)
            {
                if (z.R.Contains(raton)) mano = true;
                if (z.R.Contains(raton) != z.R.Contains(antes)) cambio = true;
            }
            Cursor = mano ? Cursors.Hand : Cursors.Default;
            if (cambio) Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            raton = new PointF(-1, -1);
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (arrastrando) { arrastrando = false; config.Guardar(); }
        }

        // ---------- dibujo ----------
        protected override void OnPaint(PaintEventArgs a)
        {
            a.Graphics.Clear(Tema.Fondo);
            a.Graphics.TranslateTransform(margen.X, margen.Y);
            a.Graphics.ScaleTransform(escala, escala);
            Pintar(a.Graphics);
        }

        // Para las capturas de pantalla: dibuja estados de ejemplo sin tocar el Bluetooth
        public Bitmap Capturar(int cual, Estado[] banda, int ver, string[] registroEjemplo, float factor)
        {
            ejemplos = banda;
            pagina = cual;
            elegido = ver;
            mensajes.Clear();
            mensajes.AddRange(registroEjemplo);
            config.Inclinar = true;
            whammyVisto = banda[ver] == null ? 0 : banda[ver].Whammy;
            Bitmap bmp = new Bitmap((int)(Ancho * factor), (int)(Alto * factor));
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Tema.Fondo);
                g.ScaleTransform(factor, factor);
                Pintar(g);
            }
            return bmp;
        }

        // Un cuadro de la animación de la pantalla de tocar, para el GIF de la documentación
        public Bitmap Cuadro(Estado[] banda, int ver, double segundos, float factor)
        {
            anim.Activo = true;
            anim.Simulado = segundos;
            ejemplos = banda;
            pagina = Tocar;
            elegido = ver;
            config.Inclinar = true;
            Estado e = banda[ver] ?? Vacio;
            whammyVisto += (e.Whammy - whammyVisto) * 0.5f;
            DetectarGolpes(e);
            Bitmap bmp = new Bitmap((int)(Ancho * factor), (int)(Alto * factor));
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Tema.Fondo);
                g.ScaleTransform(factor, factor);
                Pintar(g);
            }
            return bmp;
        }

        // desplaza una sección durante la entrada inicial
        GraphicsState Entrada(Graphics g, float retraso, float dx, float dy)
        {
            GraphicsState antes = g.Save();
            float p = anim.Pulso("intro", 0.9f);
            if (p >= 0)
            {
                float falta = 1 - Animador.Suave((p * 0.9f - retraso) / 0.5f);
                g.TranslateTransform(dx * falta, dy * falta);
            }
            return antes;
        }

        void Pintar(Graphics g)
        {
            anim.Cuadro();
            zonas.Clear();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            // contenido de la pestaña, que entra desde un lado al cambiar
            float cambio = anim.Pulso("pagina", 0.32f);
            GraphicsState estado = Entrada(g, 0.12f, 0, 220);
            if (cambio >= 0) g.TranslateTransform(direccionPagina * 160 * (1 - Animador.Suave(cambio)), 0);
            if (pagina == Tocar) PaginaTocar(g);
            else if (pagina == Conexion) PaginaConexion(g);
            else if (pagina == Teclas) PaginaTeclas(g);
            else PaginaAjustes(g);
            g.Restore(estado);

            Encabezado(g);
        }

        void Encabezado(Graphics g)
        {
            using (SolidBrush b = new SolidBrush(Tema.Fondo)) g.FillRectangle(b, -2000, -2000, 5040, 2080);

            GraphicsState estado = Entrada(g, 0, -420, 0);
            // franja roja en diagonal, como el menú del portafolio
            using (SolidBrush b = new SolidBrush(Tema.RojoOscuro))
                g.FillPolygon(b, new PointF[] { new PointF(386, 0), new PointF(400, 0), new PointF(372, 78), new PointF(358, 78) });
            Image logo = Tema.LogoDe((int)Math.Ceiling(62 * Math.Max(escala, 1.5f)));
            if (logo != null) g.DrawImage(logo, new RectangleF(18, 11, 62, 62));
            Tema.Titulo(g, "WiiGuitar", 27, Color.White, new RectangleF(88, 12, 300, 32), StringAlignment.Near, 3);
            Tema.Titulo(g, "LAGG", 27, Tema.Marca, new RectangleF(88, 42, 300, 32), StringAlignment.Near, 3);
            g.Restore(estado);

            string[] nombres = { "Tocar", "Conexión", "Teclas", "Ajustes" };
            for (int i = 0; i < nombres.Length; i++)
            {
                estado = Entrada(g, 0.06f * i, 0, -90);
                Navegacion(g, i, nombres[i], new RectangleF(410 + i * 136, 20, 134, 46));
                g.Restore(estado);
            }
            bool alguno = false;
            for (int i = 0; i < Gestor.Maximo; i++) if (De(i) != null) alguno = true;
            BotonPower(g, new RectangleF(964, 20, 56, 46), alguno);
        }
    }
}
