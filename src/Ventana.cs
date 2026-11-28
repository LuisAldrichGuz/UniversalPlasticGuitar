using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace WiiGuitarLAGG
{
    // Toda la interfaz se dibuja a mano sobre un lienzo lógico de 1040 x 720
    class Ventana : Form
    {
        public const int Ancho = 1040, Alto = 720;

        class Zona { public RectangleF R; public Action Accion; }

        readonly List<Zona> zonas = new List<Zona>();
        readonly Queue<string> pendientes = new Queue<string>();
        readonly List<string> mensajes = new List<string>();
        readonly Config config;
        readonly Gestor gestor;
        readonly bool demo;
        Estado[] ejemplos;   // solo para las capturas
        int elegido;         // jugador que se está viendo (0..3)
        static readonly Estado Vacio = new Estado();
        readonly System.Windows.Forms.Timer reloj = new System.Windows.Forms.Timer();
        NotifyIcon bandeja;
        float escala = 1f;
        PointF raton = new PointF(-1, -1);
        bool arrastrando;
        bool panelTeclas;
        int editando = -1;
        volatile bool enlazando, cerrando;
        string firma = "";
        static readonly RectangleF Deslizador = new RectangleF(712, 549, 286, 22);

        public Ventana(bool modoDemo)
        {
            demo = modoDemo;
            config = demo ? new Config() : Config.Cargar();
            gestor = new Gestor(new Teclado(config.Teclas), Log);
            gestor.SoloXbox = config.Xbox;
            gestor.InclinarActivo = config.Inclinar;
            gestor.Umbral = config.Umbral;
            gestor.MinutosSinUso = config.Apagado;

            Text = "WiiGuitar LAGG";
            BackColor = Dibujo.Fondo;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            DoubleBuffered = true;
            try { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch (ArgumentException) { }

            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) escala = g.DpiX / 96f;
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            escala = Math.Min(escala, Math.Min((area.Height - 48f) / Alto, (area.Width - 20f) / Ancho));
            ClientSize = new Size((int)(Ancho * escala), (int)(Alto * escala));

            reloj.Interval = 25;
            reloj.Tick += delegate { Refrescar(); };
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
            reloj.Start();
            Log(config.Xbox ? "Listo. Todos los jugadores usan mando Xbox virtual."
                            : "Listo. Jugador 1: teclado. Jugadores 2 a 4: mando virtual.");
            Log("Los controles ya enlazados se conectan solos. Para agregar uno, pulsa Enlazar control.");
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (demo) return;
            cerrando = true;
            reloj.Stop();
            config.Guardar();
            gestor.Detener();
            if (bandeja != null) bandeja.Dispose();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (bandeja != null && config.Bandeja && WindowState == FormWindowState.Minimized)
            {
                bandeja.Visible = true;
                Hide();
            }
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
                    if (mensajes.Count > 50) mensajes.RemoveAt(0);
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

        // solo se vuelve a dibujar cuando algo cambió
        void Refrescar()
        {
            Vaciar();
            if (De(elegido) == null)
                for (int i = 0; i < Gestor.Maximo; i++) if (De(i) != null) { elegido = i; break; }
            StringBuilder s = new StringBuilder();
            s.Append(elegido).Append(enlazando).Append(mensajes.Count > 0 ? mensajes[mensajes.Count - 1] : "");
            for (int i = 0; i < Gestor.Maximo; i++)
            {
                Estado e = De(i);
                if (e == null) { s.Append('-'); continue; }
                s.Append(e.Tipo).Append(e.Bateria);
                if (i != elegido) continue;
                s.Append(e.Brilla(0, e.Verde)).Append(e.Brilla(1, e.Rojo)).Append(e.Brilla(2, e.Amarillo))
                 .Append(e.Brilla(3, e.Azul)).Append(e.Brilla(4, e.Naranja)).Append(e.Brilla(5, e.Pedal))
                 .Append(e.Arriba).Append(e.Abajo).Append(e.Mas).Append(e.Menos).Append(e.Inclinada)
                 .Append(e.StickX).Append(',').Append(e.StickY).Append(',').Append(e.Whammy).Append(',').Append(e.Inclinacion);
            }
            if (s.ToString() == firma) return;
            firma = s.ToString();
            Invalidate();
        }

        // ---------- acciones ----------
        void Enlazar()
        {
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
        void Restablecer()
        {
            if (enlazando) { Log("Espera a que termine la búsqueda."); return; }
            enlazando = true;
            Log("Restableciendo enlaces...");
            Thread t = new Thread(delegate()
            {
                try
                {
                    int n = Bluetooth.Olvidar(true);
                    Log(n > 0 ? "Borré " + n + " enlace(s). Ahora pulsa Enlazar control y el botón rojo."
                              : "No había enlaces guardados. Pulsa Enlazar control y el botón rojo.");
                }
                catch (Exception ex) { Log("Error al restablecer: " + ex.Message); }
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

        void PonerJugador(int n)
        {
            Dispositivo d = Elegido();
            if (d == null) return;
            gestor.Mover(d, n);
            elegido = n - 1;
        }

        void ConElegido(Action<Dispositivo> accion)
        {
            Dispositivo d = Elegido();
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
            if (panelTeclas && (m.Msg == 0x100 || m.Msg == 0x104))
            {
                if (keyData == Keys.Escape)
                {
                    if (editando >= 0) editando = -1; else panelTeclas = false;
                }
                else if (editando >= 0)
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

        PointF Logico(Point p) { return new PointF(p.X / escala, p.Y / escala); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            PointF p = Logico(e.Location);
            if (!panelTeclas && RectangleF.Inflate(Deslizador, 8, 6).Contains(p)) { arrastrando = true; PonerUmbral(p.X); Invalidate(); return; }
            for (int i = zonas.Count - 1; i >= 0; i--)
                if (zonas[i].R.Contains(p)) { zonas[i].Accion(); Invalidate(); return; }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            PointF antes = raton;
            raton = Logico(e.Location);
            if (arrastrando) { PonerUmbral(raton.X); Invalidate(); return; }
            bool mano = !panelTeclas && Deslizador.Contains(raton);
            bool cambio = false;
            foreach (Zona z in zonas)
            {
                if (z.R.Contains(raton)) mano = true;
                if (z.R.Contains(raton) != z.R.Contains(antes)) cambio = true;
            }
            Cursor = mano ? Cursors.Hand : Cursors.Default;
            if (cambio) Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (arrastrando) { arrastrando = false; config.Guardar(); }
        }

        // ---------- dibujo ----------
        protected override void OnPaint(PaintEventArgs a)
        {
            a.Graphics.ScaleTransform(escala, escala);
            Pintar(a.Graphics);
        }

        // Para las capturas de pantalla: dibuja estados de ejemplo sin tocar el Bluetooth
        public Bitmap Capturar(Estado[] banda, int ver, string[] registroEjemplo, bool conPanelTeclas, float factor)
        {
            ejemplos = banda;
            elegido = ver;
            mensajes.Clear();
            mensajes.AddRange(registroEjemplo);
            panelTeclas = conPanelTeclas;
            config.Inclinar = banda[ver] != null && banda[ver].Inclinada;
            Bitmap bmp = new Bitmap((int)(Ancho * factor), (int)(Alto * factor));
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.ScaleTransform(factor, factor);
                Pintar(g);
            }
            return bmp;
        }

        void Boton(Graphics g, RectangleF r, string texto, bool principal, Action accion)
        {
            bool encima = r.Contains(raton) && !panelTeclas;
            Color fondo = principal ? (encima ? Color.FromArgb(255, 72, 90) : Dibujo.Rojo)
                                    : (encima ? Color.FromArgb(58, 58, 76) : Color.FromArgb(40, 40, 54));
            Dibujo.Caja(g, r, 10, fondo, principal ? fondo : Dibujo.Borde, 1.5f);
            Dibujo.Escribir(g, texto, 15, true, Color.White, r, StringAlignment.Center);
            Agregar(r, accion);
        }

        // botón redondo de apagado rápido
        void BotonPower(Graphics g, RectangleF r, bool activo)
        {
            bool encima = r.Contains(raton) && !panelTeclas;
            Color fondo = !activo ? Color.FromArgb(40, 40, 54) : encima ? Color.FromArgb(255, 72, 90) : Dibujo.Rojo;
            using (SolidBrush b = new SolidBrush(fondo)) g.FillEllipse(b, r);
            using (Pen p = new Pen(activo ? Color.White : Dibujo.Tenue, 3.5f))
            {
                p.StartCap = p.EndCap = LineCap.Round;
                g.DrawArc(p, r.X + 12, r.Y + 12.5f, r.Width - 24, r.Height - 24, -55, 290);
                g.DrawLine(p, r.X + r.Width / 2, r.Y + 8.5f, r.X + r.Width / 2, r.Y + 20);
            }
            Agregar(r, delegate { gestor.ApagarTodos(); });
        }

        // pestaña de un jugador en el encabezado
        void Pestana(Graphics g, int i, RectangleF r)
        {
            Estado e = De(i);
            bool activa = i == elegido, encima = r.Contains(raton) && !panelTeclas;
            Dibujo.Caja(g, r, 12, activa ? Color.FromArgb(44, 30, 42) : encima ? Color.FromArgb(32, 32, 44) : Dibujo.Tarjeta,
                        activa ? Dibujo.Rojo : Dibujo.Borde, activa ? 2.5f : 1.5f);
            string nombre = e == null ? "Libre" : e.Tipo == Instrumento.Guitarra ? "Guitarra"
                          : e.Tipo == Instrumento.Bateria ? "Batería" : "Sin instr.";
            Dibujo.Escribir(g, "J" + (i + 1), 17, true, e == null ? Dibujo.Tenue : Color.White,
                            new RectangleF(r.X + 8, r.Y + 5, 30, 24), StringAlignment.Near);
            Dibujo.Escribir(g, nombre, 12, e != null, e == null ? Dibujo.Tenue : Dibujo.Texto,
                            new RectangleF(r.X + 38, r.Y + 6, r.Width - 42, 22), StringAlignment.Near);
            if (e != null)
            {
                Color c = e.Bateria >= 0 && e.Bateria < 25 ? Color.Orange : Dibujo.Bien;
                Dibujo.Caja(g, new RectangleF(r.X + 10, r.Y + 36, 26, 12), 3, Dibujo.Fondo, c, 1.5f);
                if (e.Bateria > 0)
                    using (SolidBrush b = new SolidBrush(c)) g.FillRectangle(b, r.X + 12, r.Y + 38, 22 * e.Bateria / 100f, 8);
                Dibujo.Escribir(g, e.Bateria >= 0 ? e.Bateria + "%" : "--", 12, false, Dibujo.Texto,
                                new RectangleF(r.X + 42, r.Y + 32, 60, 20), StringAlignment.Near);
            }
            else Dibujo.Escribir(g, "sin control", 11, false, Dibujo.Tenue, new RectangleF(r.X + 8, r.Y + 32, r.Width - 12, 20), StringAlignment.Near);
            int n = i;
            Agregar(r, delegate { elegido = n; });
        }

        void Agregar(RectangleF r, Action accion)
        {
            Zona z = new Zona();
            z.R = r;
            z.Accion = accion;
            zonas.Add(z);
        }

        void Segmentos(Graphics g, RectangleF r, string[] textos, int activo, Action<int> elegir)
        {
            Dibujo.Caja(g, r, 10, Color.FromArgb(16, 16, 22), Dibujo.Borde, 1.5f);
            float w = r.Width / textos.Length;
            for (int i = 0; i < textos.Length; i++)
            {
                int n = i;
                RectangleF s = new RectangleF(r.X + i * w, r.Y, w, r.Height);
                if (i == activo) Dibujo.Caja(g, RectangleF.Inflate(s, -3, -3), 8, Dibujo.Rojo, Dibujo.Rojo, 0);
                Dibujo.Escribir(g, textos[i], 14, i == activo, i == activo ? Color.White : Dibujo.Tenue, s, StringAlignment.Center);
                Agregar(s, delegate { elegir(n); });
            }
        }

        void Interruptor(Graphics g, float x, float y, string texto, bool activo, Action accion)
        {
            Dibujo.Caja(g, new RectangleF(x, y, 44, 24), 12, activo ? Dibujo.Rojo : Color.FromArgb(54, 54, 68), Dibujo.Borde, 0);
            using (SolidBrush b = new SolidBrush(Color.White)) g.FillEllipse(b, activo ? x + 23 : x + 3, y + 3, 18, 18);
            Dibujo.Escribir(g, texto, 13, false, Dibujo.Texto, new RectangleF(x + 52, y, 236, 24), StringAlignment.Near);
            Agregar(new RectangleF(x, y, 290, 24), accion);
        }

        static void Tarjeta(Graphics g, RectangleF r, string titulo)
        {
            Dibujo.Caja(g, r, 16, Dibujo.Tarjeta, Dibujo.Borde, 1.5f);
            if (titulo != null)
                Dibujo.Escribir(g, titulo, 12, true, Dibujo.Tenue, new RectangleF(r.X + 18, r.Y + 10, r.Width - 36, 20), StringAlignment.Near);
        }

        void Pintar(Graphics g)
        {
            Estado e = De(elegido) ?? Vacio;
            zonas.Clear();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Dibujo.Fondo);

            // encabezado
            if (Icon != null)
            {
                using (Icon grande = new Icon(Icon, 48, 48)) g.DrawIcon(grande, new Rectangle(22, 16, 48, 48));
            }
            float xt = Icon != null ? 82 : 24;
            Dibujo.Escribir(g, "WiiGuitar", 30, true, Dibujo.Texto, new RectangleF(xt, 14, 180, 40), StringAlignment.Near);
            Dibujo.Escribir(g, "LAGG", 30, true, Dibujo.Rojo, new RectangleF(xt + 148, 14, 120, 40), StringAlignment.Near);
            Dibujo.Escribir(g, "Guitarra y batería de Wii en la PC", 12, false, Dibujo.Tenue, new RectangleF(xt + 3, 50, 320, 18), StringAlignment.Near);

            bool alguno = false;
            for (int i = 0; i < Gestor.Maximo; i++)
            {
                if (De(i) != null) alguno = true;
                Pestana(g, i, new RectangleF(426 + i * 135, 12, 127, 60));
            }
            BotonPower(g, new RectangleF(972, 20, 44, 44), alguno);

            // instrumento del jugador elegido
            Tarjeta(g, new RectangleF(20, 82, 1000, 356), null);
            bool conTeclado = !config.Xbox && elegido == 0;
            string[] botonesXbox = { "LT", "LB", "RB", "RT", "A", "X" };
            string[] etiquetas = new string[6];
            for (int i = 0; i < 6; i++)
                etiquetas[i] = conTeclado ? Teclado.Nombre(gestor.Teclas.Tecla(i < 5 ? i : 12)) : botonesXbox[i];
            if (e.Tipo == Instrumento.Bateria) Dibujo.Bateria(g, e, etiquetas);
            else Dibujo.Guitarra(g, e, etiquetas);
            Dibujo.Escribir(g, "JUGADOR " + (elegido + 1) + "  ·  " + (conTeclado ? "teclado" : "mando virtual"), 12, true,
                            Dibujo.Tenue, new RectangleF(40, 94, 400, 20), StringAlignment.Near);

            // tarjeta: control
            Tarjeta(g, new RectangleF(20, 452, 320, 160), "CONTROL");
            Boton(g, new RectangleF(38, 488, 178, 40), enlazando ? "Buscando..."
                  : alguno ? "Enlazar otro" : "Enlazar control", true, Enlazar);
            Boton(g, new RectangleF(224, 488, 98, 40), "Restablecer", false, Restablecer);
            Boton(g, new RectangleF(38, 536, 90, 30), "Vibrar", false, delegate { ConElegido(d => d.Vibrar()); });
            Boton(g, new RectangleF(135, 536, 90, 30), "Calibrar", false, delegate { ConElegido(d => d.Calibrar()); });
            Boton(g, new RectangleF(232, 536, 90, 30), "Apagar", false, delegate { ConElegido(d => d.Apagar()); });
            Dibujo.Escribir(g, "Mover a", 13, false, Dibujo.Texto, new RectangleF(38, 574, 70, 28), StringAlignment.Near);
            Segmentos(g, new RectangleF(110, 573, 212, 30), new string[] { "J1", "J2", "J3", "J4" }, elegido,
                      delegate(int n) { PonerJugador(n + 1); });

            // tarjeta: salida
            Tarjeta(g, new RectangleF(360, 452, 320, 160), "SALIDA");
            Segmentos(g, new RectangleF(378, 488, 284, 36), new string[] { "J1 en teclado", "Todos en Xbox" }, config.Xbox ? 1 : 0,
                      delegate(int n) { PonerSalida(n == 1); });
            Boton(g, new RectangleF(378, 534, 284, 32), "Cambiar teclas", false, delegate { panelTeclas = true; editando = -1; });
            Interruptor(g, 378, 577, "Minimizar a la bandeja", config.Bandeja, delegate { config.Bandeja = !config.Bandeja; config.Guardar(); });

            // tarjeta: inclinación
            Tarjeta(g, new RectangleF(700, 452, 320, 160), "STAR POWER");
            Interruptor(g, 712, 487, "Activar al inclinar la guitarra", config.Inclinar, delegate
            {
                config.Inclinar = !config.Inclinar;
                gestor.InclinarActivo = config.Inclinar;
                config.Guardar();
            });
            Dibujo.Escribir(g, "Ángulo necesario (arrastra la marca)", 12, false, Dibujo.Tenue, new RectangleF(712, 522, 290, 20), StringAlignment.Near);
            Dibujo.Caja(g, new RectangleF(Deslizador.X, 555, Deslizador.Width, 10), 5, Color.FromArgb(44, 44, 58), Dibujo.Borde, 0);
            float lleno = Math.Max(0, Math.Min(1, (e.Inclinacion - 8) / 20f)) * Deslizador.Width;
            if (lleno > 1) Dibujo.Caja(g, new RectangleF(Deslizador.X, 555, lleno, 10), 5, e.Inclinacion >= config.Umbral ? Dibujo.Cian : Dibujo.Rojo, Dibujo.Borde, 0);
            float marca = Deslizador.X + (config.Umbral - 8) / 20f * Deslizador.Width;
            Dibujo.Caja(g, new RectangleF(marca - 5, 549, 10, 22), 4, Color.White, Color.FromArgb(90, 90, 100), 1);
            Dibujo.Escribir(g, "Actívalo después de configurar el juego.", 12, false, Dibujo.Tenue, new RectangleF(712, 578, 295, 22), StringAlignment.Near);

            // registro
            Tarjeta(g, new RectangleF(20, 624, 660, 82), null);
            int desde = Math.Max(0, mensajes.Count - 3);
            for (int i = desde; i < mensajes.Count; i++)
                Dibujo.Escribir(g, mensajes[i], 13, false, i == mensajes.Count - 1 ? Dibujo.Texto : Dibujo.Tenue,
                                new RectangleF(38, 634 + (i - desde) * 22, 630, 20), StringAlignment.Near);

            // tarjeta: ahorro de pila
            Tarjeta(g, new RectangleF(700, 624, 320, 82), "APAGAR CONTROL SIN USO");
            int[] minutos = { 0, 5, 10, 15 };
            Segmentos(g, new RectangleF(712, 660, 296, 34), new string[] { "Nunca", "5 min", "10 min", "15 min" },
                      Array.IndexOf(minutos, config.Apagado), delegate(int n)
            {
                config.Apagado = minutos[n];
                gestor.MinutosSinUso = minutos[n];
                config.Guardar();
            });

            if (panelTeclas) PintarTeclas(g);
        }

        void PintarTeclas(Graphics g)
        {
            zonas.Clear(); // el panel tapa todo lo demás
            using (SolidBrush b = new SolidBrush(Color.FromArgb(215, 6, 6, 10))) g.FillRectangle(b, 0, 0, Ancho, Alto);
            Dibujo.Caja(g, new RectangleF(180, 130, 680, 460), 20, Dibujo.Tarjeta, Dibujo.Borde, 2);
            Dibujo.Escribir(g, "Cambiar teclas", 24, true, Dibujo.Texto, new RectangleF(210, 148, 400, 34), StringAlignment.Near);
            Dibujo.Escribir(g, editando >= 0 ? "Presiona la tecla nueva para: " + Teclado.Acciones[editando] + "  (Esc cancela)"
                                             : "Haz clic en una tecla para cambiarla. Usa las mismas en el juego.",
                            13, false, editando >= 0 ? Dibujo.Cian : Dibujo.Tenue, new RectangleF(212, 184, 620, 22), StringAlignment.Near);
            for (int i = 0; i < Teclado.Acciones.Length; i++)
            {
                int n = i;
                float x = 210 + (i / 7) * 320, y = 216 + (i % 7) * 44;
                if (i < 5) using (SolidBrush b = new SolidBrush(Dibujo.Trastes[i])) g.FillEllipse(b, x, y + 13, 12, 12);
                Dibujo.Escribir(g, Teclado.Acciones[i], 14, false, Dibujo.Texto, new RectangleF(x + (i < 5 ? 20 : 0), y, 170, 38), StringAlignment.Near);
                RectangleF r = new RectangleF(x + 175, y + 2, 115, 34);
                bool encima = r.Contains(raton);
                Dibujo.Caja(g, r, 9, editando == i ? Color.FromArgb(60, Dibujo.Cian) : Color.FromArgb(encima ? 62 : 40, encima ? 62 : 40, encima ? 80 : 54),
                            editando == i ? Dibujo.Cian : Dibujo.Borde, 1.5f);
                Dibujo.Escribir(g, editando == i ? "..." : Teclado.Nombre(gestor.Teclas.Tecla(i)), 14, true, Color.White, r, StringAlignment.Center);
                Agregar(r, delegate { editando = n; });
            }
            RectangleF restaurar = new RectangleF(210, 538, 200, 36), listo = new RectangleF(630, 538, 200, 36);
            Dibujo.Caja(g, restaurar, 10, Color.FromArgb(40, 40, 54), Dibujo.Borde, 1.5f);
            Dibujo.Escribir(g, "Restaurar originales", 14, true, Color.White, restaurar, StringAlignment.Center);
            Agregar(restaurar, delegate { for (int i = 0; i < Teclado.PorDefecto.Length; i++) CambiarTecla(i, Teclado.PorDefecto[i]); editando = -1; });
            Dibujo.Caja(g, listo, 10, Dibujo.Rojo, Dibujo.Rojo, 0);
            Dibujo.Escribir(g, "Listo", 15, true, Color.White, listo, StringAlignment.Center);
            Agregar(listo, delegate { panelTeclas = false; editando = -1; });
        }
    }
}
