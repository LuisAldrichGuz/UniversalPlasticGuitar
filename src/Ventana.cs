using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace UniversalPlasticGuitar
{
    // Ventana y navegación. Toda la interfaz se dibuja a mano sobre un lienzo lógico de 1040 x 760
    // que se ajusta al tamaño de la ventana, con el menú a la izquierda. Cada sección tiene su archivo.
    partial class Ventana : Form
    {
        public const int Ancho = 1040, Alto = 760;
        public const int Tocar = 0, Conexion = 1, Probar = 2, Jugar = 3, Controladores = 4, Teclas = 5, Ajustes = 6;

        static string Seccion(int i)
        {
            switch (i)
            {
                case Tocar: return L.T("Instrumentos", "Instruments");
                case Conexion: return L.T("Agregar instrumento", "Add an instrument");
                case Probar: return L.T("Probar", "Test");
                case Jugar: return L.T("Jugar", "Play");
                case Controladores: return "Drivers";
                case Teclas: return L.T("Teclas", "Keys");
                default: return L.T("Ajustes", "Settings");
            }
        }

        class Zona { public RectangleF R; public Action Accion; }

        readonly List<Zona> zonas = new List<Zona>();
        readonly Queue<string> pendientes = new Queue<string>();
        readonly List<string> mensajes = new List<string>();
        readonly Config config;
        readonly Gestor gestor;
        readonly Animador anim;
        readonly bool demo;
        Estado[] ejemplos;   // solo para las capturas y el video
        int pagina;          // sección visible
        int elegido;         // jugador que se está viendo (0..3)
        readonly float[] whammy = new float[4]; // suavizado para la animación, por jugador
        float whammyVisto { get { return whammy[elegido]; } }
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
        readonly bool[,] antesNotas = new bool[4, 7];
        readonly bool[] antesConectado = new bool[4];
        int vistaAntes = -1, direccion = 1;
        string ultimoMensaje = "";

        public Ventana(bool modoDemo)
        {
            demo = modoDemo;
            config = demo ? new Config() : Config.Cargar();
            if (!demo && config.Idioma.Length > 0) L.Ingles = config.Idioma == "en";
            anim = new Animador(!demo);
            gestor = new Gestor(new Teclado(config.Teclas), Log);
            gestor.SoloXbox = config.Xbox;
            gestor.MandoEstandar = config.Estandar;
            gestor.Convertir = config.Convertir;
            gestor.InclinarActivo = config.Inclinar;
            gestor.Umbral = config.Umbral;
            gestor.MinutosSinUso = config.Apagado;

            Text = "Universal Plastic Guitar";
            BackColor = Tema.Fondo;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.Sizable; // el marco de Windows se quita en Marco.cs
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
            Size = SizeFromClientSize(new Size(Math.Min(w, area.Width - marco.Width), Math.Min(h, area.Height - marco.Height)));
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
            bandeja.Text = "Universal Plastic Guitar";
            bandeja.DoubleClick += delegate { Mostrar(); };
            MenuBandeja();

            try
            {
                Directory.CreateDirectory(Config.Carpeta);
                File.WriteAllText(ArchivoLog, "");
            }
            catch (IOException) { }

            gestor.Iniciar();
            anim.Disparar("pagina");
            reloj.Start();
            Log(config.Xbox ? L.T("Listo. Todos los jugadores usan mando Xbox virtual.", "Ready. All players use a virtual Xbox gamepad.")
                            : L.T("Listo. Jugador 1: teclado. Jugadores 2 a 4: mando virtual.", "Ready. Player 1: keyboard. Players 2 to 4: virtual gamepad."));
            Log(L.T("Los controles ya enlazados se conectan solos. Para sumar uno, pulsa + en Instrumentos.",
                    "Paired remotes reconnect by themselves. To add one, press + in Instruments."));
            if (!HayViGEm) Log(L.T("Falta ViGEmBus para los mandos virtuales: instálalo desde Drivers.",
                                   "ViGEmBus is missing for virtual gamepads: install it from Drivers."));
            if (config.Actualizar) Actualizaciones.Buscar(Log, false);
        }

        void MenuBandeja()
        {
            if (bandeja == null) return;
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add(L.T("Abrir", "Open"), null, delegate { Mostrar(); });
            menu.Items.Add(L.T("Apagar controles", "Turn remotes off"), null, delegate { gestor.ApagarTodos(); });
            menu.Items.Add(L.T("Salir", "Exit"), null, delegate { Close(); });
            bandeja.ContextMenuStrip = menu;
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

        bool HayViGEm { get { return demo || Drivers.HayViGEm; } }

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

        int Conectados()
        {
            int n = 0;
            for (int i = 0; i < Gestor.Maximo; i++) if (De(i) != null) n++;
            return n;
        }

        // solo se vuelve a dibujar cuando algo cambió o hay una animación en marcha
        void Refrescar()
        {
            Vaciar();
            if (De(elegido) == null)
            {
                ampliado = false;
                for (int i = 0; i < Gestor.Maximo; i++) if (De(i) != null) { elegido = i; break; }
            }
            if (pagina == Conexion) Acomodar();

            for (int i = 0; i < Gestor.Maximo; i++)
            {
                Estado e = De(i) ?? Vacio;
                float meta = e.Whammy;
                whammy[i] += (meta - whammy[i]) * 0.32f;
                if (Math.Abs(meta - whammy[i]) < 0.7f) whammy[i] = meta;
                DetectarGolpes(i, e);
            }
            if (pagina == Probar) ActualizarPrueba(De(elegido));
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
            s.Append(pagina).Append(elegido).Append(ampliado).Append(enlazando).Append((int)whammyVisto).Append(ultimo).Append(HayViGEm)
             .Append(L.Ingles).Append(Actualizaciones.Nueva).Append(Actualizaciones.Aviso);
            if (pagina == Controladores || pagina == Conexion) s.Append(Drivers.HayMapeador);
            if (pagina == Jugar) s.Append(Juegos.Marca);
            if (pagina == Probar) s.Append((int)anim.Segundos);
            for (int i = 0; i < Gestor.Maximo; i++)
            {
                Estado e = De(i);
                if (e == null) { s.Append('-'); continue; }
                s.Append(e.Tipo).Append(e.Bateria);
                bool todos = pagina == Tocar && !ampliado; // en la cuadrícula se ven los cuatro
                if (i != elegido && !todos) continue;
                s.Append((int)whammy[i]);
                s.Append(e.Brilla(0, e.Verde)).Append(e.Brilla(1, e.Rojo)).Append(e.Brilla(2, e.Amarillo))
                 .Append(e.Brilla(3, e.Azul)).Append(e.Brilla(4, e.Naranja)).Append(e.Brilla(5, e.Pedal))
                 .Append(e.Arriba).Append(e.Abajo).Append(e.Mas).Append(e.Menos).Append(e.Inclinada)
                 .Append(e.StickX).Append(',').Append(e.StickY).Append(',').Append(e.Inclinacion).Append(',').Append(e.Angulo);
            }
            bool cambio = s.ToString() != firma;
            firma = s.ToString();
            if (cambio || anim.Moviendo) { ultimoDibujo.Restart(); Invalidate(); }
        }

        // cada pulsación nueva lanza su destello; al rasguear estallan los trastes que estén presionados
        void DetectarGolpes(int jugador, Estado e)
        {
            bool[] ahora =
            {
                e.Brilla(0, e.Verde), e.Brilla(1, e.Rojo), e.Brilla(2, e.Amarillo), e.Brilla(3, e.Azul),
                e.Brilla(4, e.Naranja), e.Brilla(5, e.Pedal), e.Arriba || e.Abajo
            };
            string nota = "nota" + jugador + "_";
            for (int i = 0; i < ahora.Length; i++)
            {
                if (ahora[i] && !antesNotas[jugador, i] && (pagina == Tocar || pagina == Probar || pagina == Conexion))
                {
                    anim.Disparar(nota + i);
                    if (i == 6) for (int k = 0; k < 5; k++) if (ahora[k]) anim.Disparar(nota + k);
                }
                antesNotas[jugador, i] = ahora[i];
            }
        }

        // ---------- acciones ----------
        void IrA(int nueva)
        {
            if (nueva == pagina) return;
            pagina = nueva;
            editando = -1;
            arrastrando = false;
            if (nueva != Probar && nueva != Tocar) ampliado = false;
            if (nueva == Jugar && !demo) Juegos.Buscar(config);
            anim.Disparar("pagina");
        }

        void Enlazar()
        {
            if (tipoNuevo != Guia.Wii) ElegirTipo(Guia.Wii);
            IrA(Conexion); // para ver los pasos mientras se enlaza
            IrPaso(2);
            if (enlazando) return;
            if (gestor.Conectados >= Gestor.Maximo)
            {
                Log(L.T("Ya hay 4 controles: es el máximo de Clone Hero.", "There are already 4 players: that is Clone Hero's limit."));
                return;
            }
            enlazando = true;
            Thread t = new Thread(delegate()
            {
                try
                {
                    Bluetooth.Enlazar(Log, delegate { return gestor.ControlesWii; }, delegate { return cerrando; },
                                      delegate(bool si) { gestor.Pausado = si; });
                }
                catch (Exception ex) { Log(L.T("Error al enlazar: ", "Pairing error: ") + ex.Message); }
                finally { enlazando = false; }
            });
            t.IsBackground = true;
            t.Start();
        }

        // borra todos los enlaces guardados en Windows, para empezar desde cero
        void BorrarEnlaces()
        {
            if (enlazando) { Log(L.T("Espera a que termine la búsqueda.", "Wait for the search to finish.")); return; }
            enlazando = true;
            Log(L.T("Borrando enlaces...", "Removing pairings..."));
            Thread t = new Thread(delegate()
            {
                try
                {
                    int n = Bluetooth.Olvidar(true);
                    Log(n > 0 ? L.T("Borré " + n + " enlace(s). Ahora pulsa Enlazar y el botón rojo.",
                                    "Removed " + n + " pairing(s). Now press Pair and the red button.")
                              : L.T("No había enlaces guardados. Pulsa Enlazar y el botón rojo.",
                                    "There were no saved pairings. Press Pair and the red button."));
                }
                catch (Exception ex) { Log(L.T("Error al borrar: ", "Error while removing: ") + ex.Message); }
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
            Log(estandar ? L.T("Mando virtual estándar (A B Y X LB): asigna los botones en el juego.",
                               "Standard virtual gamepad (A B Y X LB): bind the buttons in the game.")
                         : L.T("Mando virtual con el acomodo por defecto de Clone Hero.",
                               "Virtual gamepad with Clone Hero's default layout."));
        }

        void PonerIdioma(bool ingles)
        {
            L.Ingles = ingles;
            config.Idioma = ingles ? "en" : "es";
            if (!demo) config.Guardar();
            MenuBandeja();
        }

        void PonerJugador(int n)
        {
            Dispositivo d = Elegido();
            if (d == null) { Log(L.T("No hay control en ese puesto.", "There is nothing in that slot.")); return; }
            gestor.Mover(d, n);
            elegido = n - 1;
        }

        void ConJugador(int i, Action<Dispositivo> accion)
        {
            Dispositivo d = demo ? null : gestor.En(i + 1);
            if (d == null) Log(L.T("No hay control en ese puesto.", "There is nothing in that slot."));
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
            if (reporte != null && keyData == Keys.Escape) { reporte = null; Invalidate(); return true; }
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

        bool HayZona(PointF p)
        {
            foreach (Zona z in zonas) if (z.R.Contains(p)) return true;
            return false;
        }

        bool EnDeslizador(PointF p) { return pagina == Ajustes && reporte == null && RectangleF.Inflate(Deslizador, 10, 6).Contains(p); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            PointF p = Logico(e.Location);
            if (EnDeslizador(p)) { arrastrando = true; PonerUmbral(p.X); Invalidate(); return; }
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
            bool mano = EnDeslizador(raton);
            bool cambio = false;
            foreach (Zona z in zonas)
            {
                if (z.R.Contains(raton)) mano = true;
                if (z.R.Contains(raton) != z.R.Contains(antes)) cambio = true;
            }
            foreach (RectangleF a in conAyuda) if (a.Contains(raton) != a.Contains(antes)) cambio = true;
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

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (reporte == null) return;
            desplazado = Math.Max(0, desplazado - e.Delta / 3f);
            Invalidate();
        }

        // ---------- dibujo ----------
        protected override void OnPaint(PaintEventArgs a)
        {
            a.Graphics.Clear(Tema.Fondo);
            a.Graphics.TranslateTransform(margen.X, margen.Y);
            a.Graphics.ScaleTransform(escala, escala);
            Pintar(a.Graphics);
        }

        Bitmap Lienzo(float factor)
        {
            Bitmap bmp = new Bitmap((int)(Ancho * factor), (int)(Alto * factor));
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Tema.Fondo);
                g.ScaleTransform(factor, factor);
                Pintar(g);
            }
            return bmp;
        }

        // Para las capturas de pantalla: dibuja estados de ejemplo sin tocar el Bluetooth.
        // tipo: plataforma elegida en el asistente, o -1. grande: un jugador a pantalla completa
        public Bitmap Capturar(int cual, Estado[] banda, int ver, string[] registroEjemplo, float factor, int tipo, bool grande = false)
        {
            Poner(cual, banda, ver, tipo, grande);
            pasoGuia = 2;
            reporte = null;
            mensajes.Clear();
            mensajes.AddRange(registroEjemplo);
            for (int i = 0; i < Gestor.Maximo; i++) whammy[i] = banda[i] == null ? 0 : banda[i].Whammy;
            if (cual == Probar) PruebaDeEjemplo();
            if (cual == Jugar) Juegos.DeEjemplo();
            return Lienzo(factor);
        }

        void Poner(int cual, Estado[] banda, int ver, int tipo, bool grande)
        {
            ejemplos = banda;
            pagina = cual;
            elegido = ver;
            tipoNuevo = tipo;
            ampliado = grande;
            verRegistro = false;
            alEmpezar = new Estado[4];
            config.Inclinar = true;
        }

        public Bitmap CapturarReporte(Estado[] banda, string[] registroEjemplo, float factor)
        {
            using (Capturar(Probar, banda, 0, registroEjemplo, factor, -1)) { }
            AbrirReporte();
            return Lienzo(factor);
        }

        // Un cuadro de una escena animada, para el GIF y el video de la documentación
        public Bitmap Cuadro(int cual, Estado[] banda, int ver, int tipo, double segundos, double desdeGuia, PointF puntero, float factor, bool grande = false)
        {
            anim.Activo = true;
            anim.Simulado = segundos;
            bool otra = pagina != cual || tipoNuevo != tipo || ampliado != grande;
            Poner(cual, banda, ver, tipo, grande);
            if (otra) { anim.Disparar("pagina"); vistaAntes = -1; }
            int paso = Guia.Paso((float)desdeGuia);
            if (otra || paso != pasoGuia) anim.Disparar("paso");
            pasoGuia = paso;
            inicioGuia = (float)(segundos - (desdeGuia - Guia.Inicio(paso)));
            raton = puntero;
            for (int i = 0; i < Gestor.Maximo; i++)
            {
                Estado e = banda[i] ?? Vacio;
                whammy[i] += (e.Whammy - whammy[i]) * 0.5f;
                DetectarGolpes(i, e);
            }
            if (cual == Probar) ActualizarPrueba(banda[ver]);
            if (cual == Jugar) Juegos.DeEjemplo();
            return Lienzo(factor);
        }

        void Pintar(Graphics g)
        {
            anim.Cuadro();
            zonas.Clear();
            conAyuda.Clear();
            ayudaTexto = null;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            // la sección sube un poco y aparece al cambiar
            float cambio = anim.Pulso("pagina", 0.28f);
            GraphicsState estado = g.Save();
            if (cambio >= 0) g.TranslateTransform(0, 18 * (1 - Animador.Suave(cambio)));
            if (pagina == Tocar) PaginaTocar(g);
            else if (pagina == Conexion) PaginaConexion(g);
            else if (pagina == Probar) PaginaProbar(g);
            else if (pagina == Jugar) PaginaJugar(g);
            else if (pagina == Controladores) PaginaDrivers(g);
            else if (pagina == Teclas) PaginaTeclas(g);
            else PaginaAjustes(g);
            g.Restore(estado);
            if (cambio >= 0)
                using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(255 * (1 - Animador.Suave(cambio))), Tema.Fondo)))
                    g.FillRectangle(b, 214, 76, 830, 690);

            Encabezado(g);
            Lateral(g);
            if (reporte != null) VistaReporte(g);
            BotonesVentana(g);
            PintarAyuda(g);
        }

        void Encabezado(Graphics g)
        {
            Tema.Titulo(g, Seccion(pagina), 26, Tema.Texto, new RectangleF(230, 24, 560, 40), StringAlignment.Near);

            // cuántos instrumentos hay conectados
            int n = Conectados();
            RectangleF ficha = new RectangleF(920, 40, 96, 32);
            Tema.Redonda(g, ficha, 16, Tema.Panel);
            Tema.Contorno(g, ficha, 16, Tema.Linea, 1);
            Iconos.Dibujar(g, "Guitarra", ficha.X + 24, ficha.Y + 16, 20, n > 0 ? Tema.Bien : Tema.Tenue);
            Tema.Titulo(g, n + "/" + Gestor.Maximo, 15, n > 0 ? Tema.Texto : Tema.Tenue, new RectangleF(ficha.X + 38, ficha.Y, 52, ficha.Height), StringAlignment.Center);
            Ayuda(ficha, n == 0 ? L.T("Sin instrumentos", "No instruments") : n == 1 ? L.T("1 conectado", "1 connected")
                         : n + L.T(" conectados", " connected"));
        }

        // menú fijo a la izquierda
        void Lateral(Graphics g)
        {
            using (SolidBrush b = new SolidBrush(Tema.Lateral)) g.FillRectangle(b, -2000, -2000, 2212, 4800);
            using (Pen p = new Pen(Tema.Linea, 1)) g.DrawLine(p, 212, -2000, 212, 2800);

            Image logo = Tema.LogoDe((int)Math.Ceiling(46 * Math.Max(escala, 1.5f)));
            if (logo != null) g.DrawImage(logo, new RectangleF(16, 18, 46, 46));
            Tema.Titulo(g, "Universal", 15, Tema.Texto, new RectangleF(66, 22, 144, 20), StringAlignment.Near);
            Tema.Titulo(g, "Plastic Guitar", 15, Tema.RojoClaro, new RectangleF(66, 42, 144, 20), StringAlignment.Near);
            using (Pen p = new Pen(Tema.Linea, 1)) g.DrawLine(p, 16, 82, 196, 82);

            int[] menu = { Tocar, Probar, Jugar, Controladores, Teclas, Ajustes }; // agregar se hace desde Instrumentos
            for (int i = 0; i < menu.Length; i++)
                Navegacion(g, menu[i], Seccion(menu[i]), new RectangleF(12, 94 + i * 49, 188, 43));

            if (Actualizaciones.Nueva != null)
                BotonIcono(g, new RectangleF(12, 576, 188, 46), "Descargar", Actualizaciones.Nueva,
                           L.T("Ya salió una versión nueva", "A new version is out"), false, false, delegate { Abrir(Descargas.Versiones); });

            if (!HayViGEm)
                BotonIcono(g, new RectangleF(12, 634, 188, 46), "Alerta", "Driver",
                           L.T("Falta ViGEmBus. Viene incluido: pulsa para instalarlo.", "ViGEmBus is missing. It is included: click to install it."),
                           true, false, delegate { IrA(Controladores); InstalarDriver(Drivers.ViGEm); });

            bool alguno = false;
            for (int i = 0; i < Gestor.Maximo; i++) if (De(i) != null) alguno = true;
            BotonPower(g, new RectangleF(12, 696, 188, 44), alguno);
        }
    }
}
