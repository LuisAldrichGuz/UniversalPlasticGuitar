using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace UniversalPlasticGuitar
{
    // Secciones Instrumentos, Teclas, Ajustes y Drivers. Zona útil: x de 232 a 1016, y de 84 a 740
    partial class Ventana
    {
        string avisoViGEm, avisoMapeador;      // lo último que pasó al instalar cada driver

        void Abrir(string direccion)
        {
            try { Process.Start(direccion); }
            catch (Exception ex) { Log(L.T("No pude abrir el navegador: ", "Could not open the browser: ") + ex.Message + " " + direccion); }
        }

        // ================================================ Instrumentos ======
        void PaginaTocar(Graphics g)
        {
            if (ampliado && De(elegido) != null) Grande(g); else Cuatro(g);
        }

        // un jugador a toda la sección
        void Grande(Graphics g)
        {
            for (int i = 0; i < Gestor.Maximo; i++) PestanaJugador(g, i, new RectangleF(232 + i * 198, 84, 190, 62));

            RectangleF tarjeta = new RectangleF(232, 160, 784, 580);
            Tarjeta(g, tarjeta, null);
            Estado e = De(elegido);
            bool conTeclado = !config.Xbox && elegido == 0;
            bool bateria = e.Tipo == Instrumento.Bateria;
            Dispositivo actual = Elegido();
            bool directo = actual != null && !actual.EnviaAlJuego; // lo lee el juego, la app solo lo muestra
            Instrumentos(g, e, tarjeta, conTeclado, directo);

            Ficha(g, new RectangleF(252, 174, 40, 40), elegido, Tema.Marca, Color.White);
            Iconos.Dibujar(g, IconoDe(e), 320, 194, 34, Tema.Texto);
            Ayuda(new RectangleF(300, 174, 40, 40), Nombre(e));
            string salida = directo ? IconoOrigen(e.Origen) : conTeclado ? "Teclado" : "Mando";
            Iconos.Dibujar(g, "Siguiente", 354, 194, 20, Tema.Tenue);
            Iconos.Dibujar(g, salida, 388, 194, 30, Tema.Gris);
            Ayuda(new RectangleF(368, 174, 40, 40), directo ? L.T("El juego lo lee directo por ", "The game reads it directly over ") + e.Origen
                  : conTeclado ? L.T("Escribe como teclado", "Types as a keyboard") : L.T("Mando virtual", "Virtual gamepad"));
            BotonIcono(g, new RectangleF(940, 176, 56, 38), "Cuadricula", null, L.T("Ver los 4", "All 4 players"), false, false,
                       delegate { ampliado = false; anim.Disparar("pagina"); });

            if (!bateria)
            {
                bool estrella = e.Menos || e.Inclinada;
                Iconos.Dibujar(g, "Whammy", 264, 660, 24, whammyVisto > 1 ? Tema.Texto : Tema.Tenue);
                Ayuda(new RectangleF(250, 648, 30, 24), "Whammy");
                Medidor(g, 286, 657, 238, whammyVisto / 100f, Tema.Marca);
                Tema.Escribir(g, (int)whammyVisto + "%", 13, false, Tema.Tenue, new RectangleF(530, 650, 50, 20), StringAlignment.Near);
                int grados = e.Angulo;
                Iconos.Dibujar(g, "Angulo", 656, 660, 24, Math.Abs(grados) > 5 ? Tema.Texto : Tema.Tenue);
                Ayuda(new RectangleF(642, 648, 30, 24), L.T("Inclinación", "Tilt"));
                Medidor(g, 678, 657, 256, Math.Max(0, Math.Min(90, grados)) / 90f, estrella ? Tema.Cian : Tema.Marca);
                Tema.Escribir(g, grados + "°", 13, false, Tema.Tenue, new RectangleF(940, 650, 56, 20), StringAlignment.Near);
                float aviso = anim.Hacia("estrella", estrella ? 1 : 0, 14);
                if (aviso > 0.02f)
                {
                    RectangleF r = new RectangleF(548, 172 + 8 * aviso, 152, 32);
                    Tema.Redonda(g, r, 16, Color.FromArgb((int)(235 * aviso), Tema.Cian));
                    IconoTexto(g, r, "Estrella", "Star Power", 13, 20, Color.FromArgb((int)(255 * aviso), Tema.Fondo));
                }
            }

            // acciones del jugador elegido
            using (Pen p = new Pen(Tema.Linea, 1)) g.DrawLine(p, 252, 678, 996, 678);
            BotonIcono(g, new RectangleF(252, 689, 150, 38), "Probar", L.T("Probar", "Test"), L.T("Probar los botones", "Test the buttons"), true, false,
                       delegate { IrA(Probar); });
            if (e.Origen == "Wii")
            {
                BotonIcono(g, new RectangleF(414, 689, 60, 38), "Vibrar", null, L.T("Vibrar", "Rumble"), false, false, delegate { ConJugador(elegido, d => d.Vibrar()); });
                BotonIcono(g, new RectangleF(482, 689, 60, 38), "Calibrar", null, L.T("Calibrar", "Calibrate"), false, false, delegate { ConJugador(elegido, d => d.Calibrar()); });
                BotonIcono(g, new RectangleF(550, 689, 60, 38), "Apagar", null, L.T("Apagar este control", "Turn this remote off"), false, false, delegate { ConJugador(elegido, d => d.Apagar()); });
            }
            else
            {
                Iconos.Dibujar(g, IconoOrigen(e.Origen), 430, 708, 26, Tema.Tenue);
                Ayuda(new RectangleF(414, 689, 34, 38), L.T("Conectado por ", "Connected over ") + e.Origen);
            }
            Iconos.Dibujar(g, "Mover", 766, 708, 24, Tema.Tenue);
            Ayuda(new RectangleF(750, 692, 32, 32), L.T("Mover a otro jugador", "Move to another player"));
            Segmentos(g, new RectangleF(793, 692, 200, 32), new string[] { "1", "2", "3", "4" }, 14, elegido,
                      delegate(int n) { PonerJugador(n + 1); });
        }

        static void Medidor(Graphics g, float x, float y, float ancho, float lleno, Color c)
        {
            Tema.Redonda(g, new RectangleF(x, y, ancho, 6), 3, Tema.Control);
            if (lleno > 0.02f) Tema.Redonda(g, new RectangleF(x, y, ancho * Math.Min(1, lleno), 6), 3, c);
        }

        void PestanaJugador(Graphics g, int i, RectangleF r)
        {
            Estado e = De(i);
            bool activa = i == elegido;
            float a = anim.Hacia("pestana" + i, activa ? 1 : 0, 14);
            float h = Sobre(r);
            Tema.Redonda(g, r, 10, Tema.Mezcla(Tema.Panel, Tema.Control, h));
            Tema.Contorno(g, r, 10, Tema.Mezcla(Tema.Linea, Tema.Marca, a), 1 + a);
            float conecta = anim.Pulso("conecta" + i, 0.7f);
            if (conecta >= 0) Tema.Redonda(g, r, 10, Color.FromArgb((int)(120 * (1 - conecta)), Tema.Marca));

            Ficha(g, new RectangleF(r.X + 12, r.Y + 15, 32, 32), i, Tema.Mezcla(Tema.Control, Tema.Marca, a), e == null && !activa ? Tema.Tenue : Color.White);
            if (e != null)
            {
                Iconos.Dibujar(g, IconoDe(e), r.X + 68, r.Y + 31, 30, e.Tipo == Instrumento.Ninguno ? Tema.Tenue : Tema.Texto);
                Pila(g, r.X + 91, r.Y + 27, e.Bateria, e.Origen);
            }
            else Iconos.Dibujar(g, pagina == Tocar ? "Mas" : "Enchufe", r.X + 68, r.Y + 31, 26, Tema.Tenue);
            Destello(g, r, 10);
            Ayuda(r, e != null ? Nombre(e) + " · " + e.Origen : pagina == Tocar ? L.T("Agregar", "Add") : L.T("Sin conectar", "Not connected"));
            int n = i;
            Agregar(r, delegate { if (pagina == Tocar && De(n) == null) AgregarEn(n); else elegido = n; });
        }

        // lo que se ve escrito sobre cada pieza de la batería
        string[] Etiquetas(Estado e, bool conTeclado, bool directo)
        {
            string[] botonesXbox = !config.Estandar ? new string[] { "LT", "LB", "RB", "RT", "A", "X" }
                                                    : new string[] { "A", "B", "Y", "X", "RB", "LB" };
            if (!config.Estandar && e != null && e.Tipo == Instrumento.Bateria) { botonesXbox[4] = "X"; botonesXbox[5] = "A"; }
            string[] etiquetas = new string[6];
            for (int i = 0; i < 6; i++)
                etiquetas[i] = directo ? "" : conTeclado ? Teclado.Nombre(gestor.Teclas.Tecla(i < 5 ? i : 12)) : botonesXbox[i];
            return etiquetas;
        }

        // el instrumento en vivo, con sus destellos y la entrada al cambiar de jugador
        void Instrumentos(Graphics g, Estado e, RectangleF tarjeta, bool conTeclado, bool directo)
        {
            bool bateria = e.Tipo == Instrumento.Bateria;
            bool live = e.Tipo == Instrumento.GuitarraLive;

            int vista = elegido * 3 + (bateria ? 2 : live ? 1 : 0);
            if (vista != vistaAntes)
            {
                if (vistaAntes >= 0) { direccion = vista > vistaAntes ? 1 : -1; anim.Disparar("vista"); }
                vistaAntes = vista;
            }
            float cambio = anim.Pulso("vista", 0.35f);

            GraphicsState antes = g.Save();
            using (GraphicsPath forma = Tema.Redondo(tarjeta, 12)) g.SetClip(forma, CombineMode.Intersect);
            Dibujo.Foco(g, new RectangleF(tarjeta.X, tarjeta.Y + 20, tarjeta.Width, 490));
            if (cambio >= 0) g.TranslateTransform(direccion * 90 * (1 - Animador.Suave(cambio)), 0);
            Instrumento_(g, e, elegido, new RectangleF(246, 222, 756, 420), 624, 428, 1f, Etiquetas(e, conTeclado, directo));
            g.Restore(antes);
            if (cambio >= 0) // el instrumento nuevo aparece desde la tarjeta
                Tema.Redonda(g, RectangleF.Inflate(tarjeta, -1, -1), 12, Color.FromArgb((int)(220 * (1 - Animador.Suave(cambio))), Tema.Panel));
        }

        // guitarra (inclinada como la real) o batería (centrada en x, y con el tamaño dado)
        void Instrumento_(Graphics g, Estado e, int jugador, RectangleF area, float x, float y, float tamano, string[] etiquetas)
        {
            float[] notas = new float[6];
            for (int i = 0; i < 6; i++) notas[i] = anim.Pulso("nota" + jugador + "_" + i, 0.4f);
            float rasgueo = anim.Pulso("nota" + jugador + "_6", 0.3f);

            if (e.Tipo == Instrumento.Bateria)
            {
                GraphicsState antes = g.Save();
                g.TranslateTransform(x, y);
                g.ScaleTransform(tamano, tamano);
                g.TranslateTransform(-624, -420);
                Dibujo.Bateria(g, e, etiquetas, notas);
                Efectos.Bateria(g, notas);
                g.Restore(antes);
                return;
            }
            float angulo = anim.Hacia("giro" + jugador, Math.Max(-35, Math.Min(75, e.Angulo)), 10);
            bool estrella = e.Menos || e.Inclinada;
            if (estrella) anim.Mantener();
            Dibujo.Guitarra(g, e, whammy[jugador], area, angulo, notas, rasgueo, !estrella ? -1 : anim.Activo ? anim.Segundos : 0.7f);
        }

        // ===================================================== Teclas ======
        void PaginaTeclas(Graphics g)
        {
            Cabecera(g, new RectangleF(232, 84, 784, 656), "Teclado", L.T("Jugador 1", "Player 1"));
            if (editando >= 0)
                Tema.Escribir(g, Teclado.Accion(editando) + L.T(": presiona la tecla nueva (Esc cancela)", ": press the new key (Esc cancels)"), 14, false, Tema.Cian,
                              new RectangleF(460, 98, 536, 24), StringAlignment.Far);
            for (int i = 0; i < Teclado.Total; i++)
            {
                int n = i;
                RectangleF ficha = new RectangleF(252 + (i % 5) * 150, 142 + (i / 5) * 174, 142, 162);
                Tema.Redonda(g, ficha, 12, Tema.Fondo);
                float cx = ficha.X + ficha.Width / 2, cy = ficha.Y + 52;
                if (i < 5) Traste(g, i, cx, cy, 25);
                else
                {
                    string icono = i == 5 ? "Arriba" : i == 6 ? "Abajo" : i == 7 ? "Mas" : i == 8 ? "Estrella" : i == 9 ? "Whammy"
                                 : i == 10 ? "Izquierda" : i == 11 ? "Derecha" : "Pedal";
                    Iconos.Dibujar(g, icono, cx, cy, 52, i == 8 ? Tema.Cian : Tema.Gris);
                }
                Ayuda(new RectangleF(ficha.X, ficha.Y, ficha.Width, 96), Teclado.Accion(i));
                RectangleF r = new RectangleF(ficha.X + 14, ficha.Y + 100, ficha.Width - 28, 46);
                bool si = editando == i;
                float h = Sobre(r);
                if (si) anim.Mantener();
                float late = si && anim.Activo ? (float)Math.Abs(Math.Sin(anim.Segundos * 5)) : 0;
                Tema.Redonda(g, r, 8, si ? Tema.Mezcla(Tema.Marca, Tema.RojoOscuro, late) : Tema.Mezcla(Tema.Control, Color.FromArgb(52, 59, 66), h));
                Tema.Contorno(g, r, 8, si ? Tema.RojoClaro : Tema.Linea, 1);
                Destello(g, r, 8);
                Tema.Titulo(g, si ? "..." : Teclado.Nombre(gestor.Teclas.Tecla(i)), 17, Color.White, r, StringAlignment.Center);
                Ayuda(r, L.T("Cambiar la tecla: ", "Change the key: ") + Teclado.Accion(i));
                Agregar(r, delegate { editando = n; });
            }
            BotonIcono(g, new RectangleF(840, 682, 156, 40), "Reiniciar", L.T("Originales", "Defaults"), L.T("Restaurar las teclas originales", "Restore the default keys"), false, false,
                       delegate { for (int i = 0; i < Teclado.PorDefecto.Length; i++) CambiarTecla(i, Teclado.PorDefecto[i]); editando = -1; });
        }

        // ===================================================== Ajustes =====
        void PaginaAjustes(Graphics g)
        {
            Estado e = De(elegido) ?? Vacio;

            Cabecera(g, new RectangleF(232, 84, 384, 284), "Mando", L.T("Salida", "Output"));
            RectangleF salida = new RectangleF(255, 132, 338, 40);
            Segmentos(g, salida, new string[] { "J1", L.T("Todos", "All") }, 15, config.Xbox ? 1 : 0, delegate(int n) { PonerSalida(n == 1); },
                      new string[] { "Teclado", "Mando" });
            Ayuda(salida, config.Xbox ? L.T("Todos los jugadores usan un mando virtual. Es lo que pide YARG.", "Every player uses a virtual gamepad. YARG needs this.")
                                      : L.T("El jugador 1 usa teclado: no hay que configurar nada.", "Player 1 uses the keyboard: nothing to set up."));
            RectangleF mando = new RectangleF(255, 188, 338, 40);
            Segmentos(g, mando, new string[] { "Clone Hero", L.T("Estándar", "Standard") }, 14, config.Estandar ? 1 : 0, delegate(int n) { PonerMando(n == 1); });
            Ayuda(mando, config.Estandar ? L.T("Mando virtual como guitarra de Xbox 360: asigna los botones en el juego. Úsalo para YARG.", "Virtual gamepad like an Xbox 360 guitar: bind it in the game. Use it for YARG.")
                                         : L.T("Mando virtual con el acomodo que Clone Hero asigna solo.", "Virtual gamepad with the layout Clone Hero binds by itself."));
            for (int i = 0; i < Gestor.Maximo; i++) // cómo sale cada jugador
            {
                RectangleF r = new RectangleF(255 + i * 86, 252, 80, 94);
                bool teclas = !config.Xbox && i == 0;
                Tema.Redonda(g, r, 10, Tema.Fondo);
                Tema.Titulo(g, (i + 1).ToString(), 15, Tema.Tenue, new RectangleF(r.X, r.Y + 8, r.Width, 22), StringAlignment.Center);
                Iconos.Dibujar(g, teclas ? "Teclado" : "Mando", r.X + 40, r.Y + 60, 42, teclas ? Tema.Texto : Tema.RojoClaro);
                Ayuda(r, L.T("Jugador ", "Player ") + (i + 1) + ": " + (teclas ? L.T("teclado", "keyboard") : L.T("mando virtual", "virtual gamepad")));
            }

            Cabecera(g, new RectangleF(632, 84, 384, 284), "Estrella", "Star Power");
            Interruptor(g, 652, 134, 344, "Guitarra", L.T("Al levantarla", "By raising it"), config.Inclinar, delegate
            {
                config.Inclinar = !config.Inclinar;
                gestor.InclinarActivo = config.Inclinar;
                config.Guardar();
            });
            Iconos.Dibujar(g, "Angulo", 664, 203, 24, Tema.Gris);
            Tema.Titulo(g, config.Umbral.ToString(), 18, Tema.Texto, new RectangleF(916, 190, 80, 26), StringAlignment.Far);
            Ayuda(new RectangleF(652, 190, 120, 28), L.T("Ángulo necesario. Inclina la guitarra para ver el nivel en vivo.", "Angle needed. Tilt the guitar to see the level live."));
            BarraAngulo(g, e.Inclinacion);
            RectangleF tambien = new RectangleF(652, 282, 344, 64);
            Tema.Redonda(g, tambien, 10, Tema.Fondo);
            Tema.Titulo(g, "−", 30, Tema.Texto, new RectangleF(756, 282, 40, 62), StringAlignment.Center);
            Tema.Titulo(g, "=", 22, Tema.Tenue, new RectangleF(804, 282, 40, 62), StringAlignment.Center);
            Iconos.Dibujar(g, "Estrella", 872, 314, 34, Tema.Cian);
            Ayuda(tambien, L.T("El botón − también activa Star Power. En el juego la barra debe estar a la mitad.", "The − button also triggers Star Power. In the game the meter must be half full."));

            Cabecera(g, new RectangleF(232, 380, 784, 112), "Reloj", L.T("Apagar sin uso", "Idle power off"));
            int[] minutos = { 0, 5, 10, 15 };
            Segmentos(g, new RectangleF(255, 430, 420, 36), new string[] { L.T("Nunca", "Never"), "5 min", "10 min", "15 min" }, 13,
                      Array.IndexOf(minutos, config.Apagado), delegate(int n)
            {
                config.Apagado = minutos[n];
                gestor.MinutosSinUso = minutos[n];
                config.Guardar();
            });
            RectangleF combo = new RectangleF(720, 428, 276, 40);
            Tema.Redonda(g, combo, 10, Tema.Fondo);
            Tema.Titulo(g, "+  −   2 s", 18, Tema.Texto, new RectangleF(756, 428, 120, 40), StringAlignment.Center);
            Iconos.Dibujar(g, "Siguiente", 900, 448, 22, Tema.Tenue);
            Iconos.Dibujar(g, "Apagar", 940, 448, 26, Tema.RojoClaro);
            Ayuda(combo, L.T("Mantén + y − durante 2 segundos para apagar el control.", "Hold + and − for 2 seconds to turn the remote off."));

            Cabecera(g, new RectangleF(232, 504, 784, 236), "Ajustes", "App");
            Interruptor(g, 252, 548, 744, "Bandeja", L.T("Minimizar junto al reloj", "Minimize next to the clock"), config.Bandeja,
                        delegate { config.Bandeja = !config.Bandeja; config.Guardar(); });
            Interruptor(g, 252, 590, 744, "Mover", L.T("Convertir USB / Xbox", "Convert USB / Xbox"), config.Convertir, delegate
            {
                config.Convertir = !config.Convertir;
                gestor.Convertir = config.Convertir;
                config.Guardar();
            });
            Ayuda(new RectangleF(252, 590, 300, 26), config.Convertir ? L.T("Pasa los instrumentos USB y Xbox a teclado o mando virtual. Quita el original en el juego para no duplicar.", "Sends USB and Xbox instruments as keyboard or virtual gamepad. Remove the original in the game to avoid doubles.")
                                                                      : L.T("Apagado (recomendado): Clone Hero y YARG ya los leen solos.", "Off (recommended): Clone Hero and YARG already read them."));
            Interruptor(g, 252, 632, 674, "Campana", L.T("Avisar versiones nuevas", "New version alerts"), config.Actualizar, delegate
            {
                config.Actualizar = !config.Actualizar;
                config.Guardar();
                if (config.Actualizar) Actualizaciones.Buscar(Log, false);
            });
            BotonIcono(g, new RectangleF(940, 627, 56, 36), "Buscar", null, L.T("Buscar ahora. Solo consulta GitHub; no manda datos tuyos.", "Check now. It only asks GitHub; none of your data is sent."),
                       false, Actualizaciones.Buscando, delegate { Actualizaciones.Buscar(Log, true); });
            if (Actualizaciones.Aviso != null)
                Tema.Escribir(g, Actualizaciones.Aviso, 13, false, Tema.Cian, new RectangleF(280, 668, 716, 20), StringAlignment.Near);
            Iconos.Dibujar(g, "Idioma", 263, 714, 21, Tema.Gris);
            Segmentos(g, new RectangleF(756, 698, 237, 32), new string[] { "Español", "English" }, 13, L.Ingles ? 1 : 0,
                      delegate(int n) { PonerIdioma(n == 1); });
        }

        // ===================================================== Drivers =====
        void PaginaDrivers(Graphics g)
        {
            Driver(g, 84, "ViGEmBus", L.T("Mandos virtuales: jugadores 2 a 4, «Todos Xbox» y YARG. Viene incluido; Windows pedirá permiso.", "Virtual gamepads: players 2 to 4, “All Xbox” and YARG. Included; Windows will ask for permission."),
                   false, HayViGEm, true, avisoViGEm, delegate { InstalarDriver(Drivers.ViGEm); });
            Driver(g, 206, "RB4InstrumentMapper", L.T("Solo para instrumentos de Xbox One. Viene incluido; Windows pedirá permiso.", "Only for Xbox One instruments. Included; Windows will ask for permission."),
                   true, Drivers.HayMapeador, false, avisoMapeador, delegate { InstalarDriver(Drivers.Mapeador); });

            Cabecera(g, new RectangleF(232, 328, 784, 138), "Palomita", L.T("Ya en Windows", "Built into Windows"));
            Incluido(g, 252, "Bluetooth", "Bluetooth", L.T("La app enlaza los controles de Wii sin pedir PIN.", "The app pairs Wii Remotes without asking for a PIN."));
            Incluido(g, 504, "Usb", "USB", L.T("Instrumentos USB de PlayStation y Wii: usan el controlador normal.", "PlayStation and Wii USB instruments: they use the standard driver."));
            Incluido(g, 756, "MandoXbox", "Xbox 360", L.T("Instrumentos de Xbox 360 y .NET Framework: no hay que instalar nada.", "Xbox 360 instruments and .NET Framework: nothing to install."));

            Cabecera(g, new RectangleF(232, 482, 784, 126), "Mando", L.T("Juegos", "Games"));
            BotonIcono(g, new RectangleF(252, 534, 366, 52), "Descargar", "Clone Hero", L.T("Página oficial de Clone Hero (no viene incluido)", "Official Clone Hero page (not included)"),
                       false, false, delegate { Abrir(Descargas.CloneHero); });
            BotonIcono(g, new RectangleF(630, 534, 366, 52), "Descargar", "YARG", L.T("Página oficial de YARG (no viene incluido)", "Official YARG page (not included)"),
                       false, false, delegate { Abrir(Descargas.Yarg); });

            Tarjeta(g, new RectangleF(232, 624, 784, 116), null);
            Tema.Titulo(g, "Universal Plastic Guitar " + Programa.Version, 17, Tema.Texto, new RectangleF(252, 654, 420, 28), StringAlignment.Near);
            Tema.Escribir(g, L.T("Código abierto · MIT", "Open source · MIT"), 13, false, Tema.Tenue, new RectangleF(253, 684, 420, 22), StringAlignment.Near);
            Ayuda(new RectangleF(252, 654, 300, 52), L.T("Incluye los instaladores de ViGEmBus (BSD) y RB4InstrumentMapper (MIT).", "Includes the ViGEmBus (BSD) and RB4InstrumentMapper (MIT) installers."));
            BotonIcono(g, new RectangleF(836, 658, 160, 48), "Github", "GitHub", null, false, false, delegate { Abrir(Descargas.Proyecto); });
        }

        void InstalarDriver(Drivers.Paquete p)
        {
            Drivers.Instalar(p, delegate(string s)
            {
                Log(s);
                if (p == Drivers.ViGEm) avisoViGEm = s; else avisoMapeador = s;
            });
        }

        void Driver(Graphics g, float y, string nombre, string para, bool xboxOne, bool instalado, bool necesario, string aviso, Action instalar)
        {
            Cabecera(g, new RectangleF(232, y, 784, 108), "Driver", nombre);
            float x = 280 + AnchoTitulo(g, nombre) + 18;
            if (instalado) Palomita(g, x + 13, y + 26, 13, Tema.Bien);
            else Iconos.Dibujar(g, "Alerta", x + 13, y + 26, 24, necesario ? Tema.Aviso : Tema.Tenue);
            Ayuda(new RectangleF(x, y + 13, 26, 26), instalado ? L.T("Instalado", "Installed") : L.T("Sin instalar", "Not installed"));

            // para qué sirve, en dibujo
            if (xboxOne) Logos.Dibujar(g, Guia.XboxOne, new RectangleF(252, y + 50, 108, 44), 0);
            else
            {
                Iconos.Dibujar(g, "Mando", 274, y + 72, 40, Tema.Gris);
                Tema.Titulo(g, "2–4", 18, Tema.Gris, new RectangleF(298, y + 57, 60, 30), StringAlignment.Near);
            }
            Ayuda(new RectangleF(252, y + 50, 112, 44), para);
            if (aviso != null)
                Tema.Parrafo(g, aviso, 13, Tema.Cian, new RectangleF(382, y + 50, 440, 44));
            BotonIcono(g, new RectangleF(846, y + 40, 150, 46), instalado ? "Reiniciar" : "Descargar", null,
                       instalado ? L.T("Reinstalar", "Reinstall") : L.T("Instalar", "Install"), !instalado && necesario, false, instalar);
        }

        static float AnchoTitulo(Graphics g, string s)
        {
            using (Font f = new Font("Segoe UI Semibold", 16, FontStyle.Regular, GraphicsUnit.Pixel)) return g.MeasureString(s, f).Width;
        }

        static void Palomita(Graphics g, float x, float y, float radio, Color c)
        {
            Tema.Circulo(g, x, y, radio, Color.FromArgb(46, c));
            using (Pen p = new Pen(c, Math.Max(1.8f, radio * 0.22f)))
            {
                p.StartCap = p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;
                g.DrawLines(p, new PointF[] { new PointF(x - radio * 0.5f, y), new PointF(x - radio * 0.14f, y + radio * 0.38f), new PointF(x + radio * 0.52f, y - radio * 0.36f) });
            }
        }

        // algo que Windows ya trae
        void Incluido(Graphics g, float x, string icono, string nombre, string ayuda)
        {
            RectangleF r = new RectangleF(x, 380, 240, 68);
            Tema.Redonda(g, r, 10, Tema.Fondo);
            Iconos.Dibujar(g, icono, x + 36, 414, 34, Tema.Texto);
            Tema.Titulo(g, nombre, 15, Tema.Gris, new RectangleF(x + 68, 400, 128, 28), StringAlignment.Near);
            Palomita(g, x + 212, 414, 13, Tema.Bien);
            Ayuda(r, ayuda);
        }
    }
}
