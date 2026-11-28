using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WiiGuitarLAGG
{
    // Contenido de cada pestaña (zona útil: de y = 92 a 746)
    partial class Ventana
    {
        // ====================================================== Tocar ======
        void PaginaTocar(Graphics g)
        {
            Estado e = De(elegido) ?? Vacio;
            for (int i = 0; i < Gestor.Maximo; i++) PestanaJugador(g, i, new RectangleF(20 + i * 251, 92, 247, 54));

            RectangleF tarjeta = new RectangleF(20, 160, 1000, 484);
            Tarjeta(g, tarjeta, null);
            bool conTeclado = !config.Xbox && elegido == 0;
            bool libre = e.Tipo != Instrumento.Guitarra && e.Tipo != Instrumento.Bateria;
            bool bateria = e.Tipo == Instrumento.Bateria || (libre && verBateria[elegido]);
            Instrumentos(g, e, tarjeta, conTeclado, bateria);

            Tema.Titulo(g, "Jugador " + (elegido + 1), 19, Color.White, new RectangleF(44, 174, 260, 28), StringAlignment.Near, 2);
            Tema.Escribir(g, conTeclado ? "teclado" : "mando virtual", 14, false, Tema.Tenue, new RectangleF(45, 202, 200, 20), StringAlignment.Near);
            if (libre)
            {
                // sin instrumento conectado se puede elegir cuál ver; al conectar uno cambia solo
                Segmentos(g, new RectangleF(400, 178, 240, 36), new string[] { "Guitarra", "Batería" }, 14, bateria ? 1 : 0,
                          delegate(int n) { verBateria[elegido] = n == 1; });
            }

            if (!bateria)
            {
                bool estrella = e.Menos || e.Inclinada;
                Tema.Titulo(g, "Whammy", 14, whammyVisto > 1 ? Tema.RojoClaro : Tema.Tenue, new RectangleF(612, 606, 130, 22), StringAlignment.Near, 0);
                for (int k = 0; k < 20; k++)
                    Tema.Forma(g, Tema.Para(new RectangleF(730 + k * 13.5f, 608, 15, 18), 5),
                               whammyVisto > k * 5 + 1 ? Tema.Marca : Tema.Control, 0);
                float aviso = anim.Hacia("estrella", estrella ? 1 : 0, 14);
                if (aviso > 0.02f)
                {
                    float late = estrella && anim.Activo ? 3 * (float)Math.Abs(Math.Sin(anim.Segundos * 6)) : 0;
                    RectangleF r = RectangleF.Inflate(new RectangleF(790, 140 + 38 * aviso, 206, 34), late, late * 0.5f);
                    Tema.Forma(g, Tema.Para(r, 9), Color.FromArgb((int)(255 * aviso), Tema.Cian), 4);
                    Tema.Titulo(g, "Star Power", 17, Color.FromArgb((int)(255 * aviso), Tema.Fondo), r, StringAlignment.Center, 0);
                }
            }

            // acciones del jugador elegido
            Tarjeta(g, new RectangleF(20, 660, 1000, 84), null);
            if (De(elegido) == null)
            {
                Tema.Escribir(g, "No hay control en este puesto.", 16, false, Tema.Gris, new RectangleF(44, 660, 500, 84), StringAlignment.Near);
                Boton(g, new RectangleF(736, 678, 264, 48), enlazando ? "Buscando" : "Enlazar control", 17, true, enlazando, Enlazar);
            }
            else
            {
                Boton(g, new RectangleF(42, 680, 128, 44), "Vibrar", 15, false, false, delegate { ConJugador(elegido, d => d.Vibrar()); });
                Boton(g, new RectangleF(180, 680, 128, 44), "Calibrar", 15, false, false, delegate { ConJugador(elegido, d => d.Calibrar()); });
                Boton(g, new RectangleF(318, 680, 128, 44), "Apagar", 15, false, false, delegate { ConJugador(elegido, d => d.Apagar()); });
                Tema.Escribir(g, "Mover a", 15, false, Tema.Gris, new RectangleF(678, 680, 90, 44), StringAlignment.Near);
                Segmentos(g, new RectangleF(766, 684, 228, 36), new string[] { "J1", "J2", "J3", "J4" }, 16, elegido,
                          delegate(int n) { PonerJugador(n + 1); });
            }
        }

        // pestaña de un jugador
        void PestanaJugador(Graphics g, int i, RectangleF r)
        {
            Estado e = De(i);
            bool activa = i == elegido;
            float a = anim.Hacia("pestana" + i, activa ? 1 : 0, 14);
            float h = anim.Hacia("sobre" + Clave(r), Encima(r) ? 1 : 0, 16);
            Color fondo = Tema.Mezcla(Tema.Mezcla(Tema.Panel, Tema.RojoOscuro, h), Tema.Marca, a);
            Tema.Forma(g, Tema.Para(r, 11), fondo, 3 + 2 * a);
            float conecta = anim.Pulso("conecta" + i, 0.7f);
            if (conecta >= 0) Tema.Forma(g, Tema.Para(r, 11), Color.FromArgb((int)(220 * (1 - conecta)), 255, 255, 255), 0);

            Color letra = e == null && !activa ? Tema.Tenue : Color.White;
            Tema.Titulo(g, "J" + (i + 1), 24, letra, new RectangleF(r.X + 14, r.Y + 11, 56, 32), StringAlignment.Near, 2);
            Tema.Escribir(g, Nombre(e), 14, e != null, letra, new RectangleF(r.X + 74, r.Y + 6, r.Width - 84, 22), StringAlignment.Near);
            if (e != null) Pila(g, r.X + 78, r.Y + 34, e.Bateria, activa, conecta >= 0 ? Animador.Suave(conecta) : 1);
            else Tema.Escribir(g, "sin control", 12, false, letra, new RectangleF(r.X + 74, r.Y + 28, r.Width - 84, 20), StringAlignment.Near);
            Destello(g, r);
            int n = i;
            Agregar(r, delegate { elegido = n; });
        }

        // el instrumento en vivo, con sus destellos y la entrada al cambiar de jugador
        void Instrumentos(Graphics g, Estado e, RectangleF tarjeta, bool conTeclado, bool bateria)
        {
            string[] botonesXbox = !config.Estandar ? new string[] { "LT", "LB", "RB", "RT", "A", "X" }
                : bateria ? new string[] { "A", "B", "Y", "X", "RB", "LB" }
                : new string[] { "A", "B", "Y", "X", "LB", "-" };
            string[] etiquetas = new string[6];
            for (int i = 0; i < 6; i++)
                etiquetas[i] = conTeclado ? Teclado.Nombre(gestor.Teclas.Tecla(i < 5 ? i : 12)) : botonesXbox[i];

            int vista = elegido * 2 + (bateria ? 1 : 0);
            if (vista != vistaAntes)
            {
                if (vistaAntes >= 0) { direccion = vista > vistaAntes ? 1 : -1; anim.Disparar("vista"); }
                vistaAntes = vista;
            }
            float cambio = anim.Pulso("vista", 0.45f);

            float[] notas = new float[6];
            for (int i = 0; i < 6; i++) notas[i] = anim.Pulso("nota" + i, 0.4f);
            float rasgueo = anim.Pulso("nota6", 0.3f);

            GraphicsState antes = g.Save();
            using (GraphicsPath forma = Tema.Cortada(tarjeta, 15)) g.SetClip(forma, CombineMode.Intersect);
            if (cambio >= 0) g.TranslateTransform(direccion * 700 * (1 - Animador.Suave(cambio)), 0);
            if (bateria)
            {
                g.TranslateTransform(0, 130);
                // los platillos se balancean y se van calmando
                Dibujo.GiroAmarillo = notas[2] >= 0 ? -(float)(Math.Sin(notas[2] * 22) * 9 * (1 - notas[2])) : 0;
                Dibujo.GiroNaranja = notas[4] >= 0 ? (float)(Math.Sin(notas[4] * 22) * 9 * (1 - notas[4])) : 0;
                Dibujo.Bateria(g, e, etiquetas, elegido);
                Efectos.Bateria(g, notas);
            }
            else
            {
                g.TranslateTransform(0, 134);
                Dibujo.Guitarra(g, e, whammyVisto, etiquetas, elegido);
                Efectos.Guitarra(g, notas, rasgueo);
                if ((e.Menos || e.Inclinada) && anim.Activo) { anim.Mantener(); Efectos.StarPower(g, anim.Segundos); }
            }
            g.Restore(antes);

            if (cambio >= 0) // franja roja que barre la tarjeta
            {
                GraphicsState barrido = g.Save();
                using (GraphicsPath forma = Tema.Cortada(tarjeta, 15)) g.SetClip(forma, CombineMode.Intersect);
                float x = direccion > 0 ? 1100 - 1340 * Animador.Suave(cambio) : -220 + 1340 * Animador.Suave(cambio);
                using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(230 * (1 - cambio)), Tema.Marca)))
                    g.FillPolygon(b, new PointF[]
                    {
                        new PointF(x + 120, tarjeta.Y), new PointF(x + 200, tarjeta.Y),
                        new PointF(x + 80, tarjeta.Bottom), new PointF(x, tarjeta.Bottom)
                    });
                g.Restore(barrido);
            }
        }

        // =================================================== Conexión ======
        void PaginaConexion(Graphics g)
        {
            int conectados = 0;
            for (int i = 0; i < Gestor.Maximo; i++) if (De(i) != null) conectados++;

            Tarjeta(g, new RectangleF(20, 92, 396, 462), "Enlazar");
            Boton(g, new RectangleF(40, 140, 356, 56), enlazando ? "Buscando" + new string('.', (int)(anim.Segundos * 3) % 4)
                  : conectados > 0 ? "Enlazar otro" : "Enlazar control", 21, true, enlazando, Enlazar);
            // animación de los pasos; mientras busca se queda en el del botón rojo
            anim.Mantener();
            float momento = !anim.Activo ? 7.6f : enlazando ? 5.8f + anim.Segundos % 3.55f : anim.Segundos;
            Guia.Dibujar(g, new RectangleF(40, 210, 356, 267), momento);
            Boton(g, new RectangleF(40, 494, 356, 40), "Borrar enlaces guardados", 13, false, false, BorrarEnlaces);

            Tarjeta(g, new RectangleF(20, 570, 396, 174), "Controles");
            for (int i = 0; i < Gestor.Maximo; i++)
            {
                Estado e = De(i);
                float x = 40 + (i % 2) * 182, y = 614 + (i / 2) * 62;
                RectangleF fila = new RectangleF(x, y, 174, 54);
                Tema.Forma(g, Tema.Para(fila, 9), Tema.Fondo, 0);
                float conecta = anim.Pulso("conecta" + i, 0.7f);
                if (conecta >= 0) Tema.Forma(g, Tema.Para(fila, 9), Color.FromArgb((int)(200 * (1 - conecta)), Tema.Marca), 0);
                Tema.Titulo(g, "J" + (i + 1), 18, e == null ? Tema.Tenue : Color.White, new RectangleF(x + 12, y + 12, 40, 30), StringAlignment.Near, 2);
                Tema.Escribir(g, e == null ? "Libre" : e.Tipo == Instrumento.Guitarra || e.Tipo == Instrumento.Bateria ? Nombre(e) : "...",
                              13, e != null, e == null ? Tema.Tenue : Color.White, new RectangleF(x + 56, y + 5, 112, 22), StringAlignment.Near);
                if (e == null) continue;
                Pila(g, x + 59, y + 33, e.Bateria, false, 1);
            }

            Consola(g, new RectangleF(432, 92, 588, 652));
        }

        // registro de lo que va pasando; lo nuevo entra deslizándose desde abajo
        void Consola(Graphics g, RectangleF r)
        {
            Tarjeta(g, r, "Consola");
            if (enlazando) // radar mientras busca
            {
                anim.Mantener();
                float cx = r.Right - 32, cy = r.Y + 25;
                for (int k = 0; k < 2; k++)
                {
                    float p = (anim.Segundos * 0.9f + k * 0.5f) % 1;
                    Tema.Aro(g, cx, cy, 4 + 14 * p, Color.FromArgb((int)(255 * (1 - p)), Tema.Cian), 2);
                }
                Tema.Circulo(g, cx, cy, 3, Tema.Cian);
            }
            RectangleF caja = new RectangleF(r.X + 18, r.Y + 50, r.Width - 36, r.Height - 68);
            Tema.Forma(g, Tema.Cortada(caja, 10), Tema.Fondo, 0);

            GraphicsState antes = g.Save();
            g.SetClip(RectangleF.Inflate(caja, -4, -4), CombineMode.Intersect);
            float nuevo = anim.Pulso("mensaje", 0.35f);
            float falta = nuevo >= 0 ? 1 - Animador.Suave(nuevo) : 0;
            using (Font f = new Font("Consolas", 14, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                float y = caja.Bottom - 10 + 24 * falta;
                for (int i = mensajes.Count - 1; i >= 0 && y > caja.Y; i--)
                {
                    string m = mensajes[i];
                    string hora = m.Length > 11 ? m.Substring(0, 8) : "";
                    string texto = m.Length > 11 ? m.Substring(11) : m;
                    float alto = g.MeasureString(texto, f, (int)caja.Width - 108).Height;
                    y -= alto + 7;
                    bool ultimo = i == mensajes.Count - 1;
                    Color c = ultimo ? Color.White : Tema.Gris;
                    if (texto.StartsWith("¡") || texto.Contains("detectada")) c = Tema.Bien;
                    else if (texto.Contains("No ") || texto.Contains("rror") || texto.Contains("perdió")) c = Tema.RojoClaro;
                    if (ultimo) c = Color.FromArgb((int)(255 * (1 - falta)), c);
                    using (SolidBrush b = new SolidBrush(Tema.Tenue)) g.DrawString(hora, f, b, caja.X + 12, y);
                    using (SolidBrush b = new SolidBrush(c)) g.DrawString(texto, f, b, new RectangleF(caja.X + 94, y, caja.Width - 108, alto + 2));
                }
            }
            g.Restore(antes);
        }

        // ===================================================== Teclas ======
        void PaginaTeclas(Graphics g)
        {
            Tema.Forma(g, Tema.Cortada(new RectangleF(20, 92, 1000, 652), 34), Tema.Marca, 6);
            Tema.Titulo(g, "Teclas", 32, Color.White, new RectangleF(60, 112, 500, 46), StringAlignment.Near, 4);
            Tema.Escribir(g, editando >= 0 ? "Presiona la tecla nueva para: " + Teclado.Acciones[editando] + "  (Esc cancela)"
                                           : "Se usan con el jugador 1. Haz clic en una para cambiarla y usa la misma en el juego.",
                          15, editando >= 0, Color.White, new RectangleF(62, 160, 920, 24), StringAlignment.Near);
            for (int i = 0; i < Teclado.Acciones.Length; i++)
            {
                int n = i;
                float x = 60 + (i / 7) * 488, y = 202 + (i % 7) * 66;
                if (i < 5)
                {
                    Tema.Forma(g, Tema.Para(new RectangleF(x, y + 13, 26, 23), 7), Color.White, 0);
                    Tema.Forma(g, Tema.Para(new RectangleF(x + 3, y + 16, 20, 17), 5), Tema.Trastes[i], 0);
                }
                Tema.Escribir(g, Teclado.Acciones[i], 18, true, Color.White, new RectangleF(x + (i < 5 ? 40 : 0), y, 230, 48), StringAlignment.Near);
                RectangleF r = new RectangleF(x + 270, y + 2, 164, 46);
                bool si = editando == i;
                float h = anim.Hacia("tecla" + i, Encima(r) ? 1 : 0, 16);
                float late = si && anim.Activo ? (float)Math.Abs(Math.Sin(anim.Segundos * 5)) : 0;
                if (si) anim.Mantener();
                Tema.Forma(g, Tema.Para(r, 11), si ? Tema.Mezcla(Color.White, Tema.Cian, late) : Tema.Mezcla(Tema.Fondo, Tema.RojoOscuro, h), 5);
                Destello(g, r);
                Tema.Titulo(g, si ? "..." : Teclado.Nombre(gestor.Teclas.Tecla(i)), 18, si ? Tema.Fondo : Color.White, r, StringAlignment.Center, 0);
                Agregar(r, delegate { editando = n; });
            }
            RectangleF originales = new RectangleF(756, 664, 226, 48);
            Tema.Forma(g, Tema.Para(originales, 11), Tema.Mezcla(Color.White, Tema.Gris, anim.Hacia("originales", Encima(originales) ? 1 : 0, 16)), 5);
            Destello(g, originales);
            Tema.Titulo(g, "Originales", 17, Tema.Fondo, originales, StringAlignment.Center, 0);
            Agregar(originales, delegate { for (int i = 0; i < Teclado.PorDefecto.Length; i++) CambiarTecla(i, Teclado.PorDefecto[i]); editando = -1; });
        }

        void Abrir(string direccion)
        {
            try { Process.Start(direccion); }
            catch (Exception ex) { Log("No pude abrir el navegador: " + ex.Message + ". Entra a " + direccion); }
        }

        // ===================================================== Ajustes =====
        static void Nota(Graphics g, string texto, float x, float y, float ancho)
        {
            Tema.Escribir(g, texto, 14, false, Tema.Tenue, new RectangleF(x, y, ancho, 22), StringAlignment.Near);
        }

        void PaginaAjustes(Graphics g)
        {
            Estado e = De(elegido) ?? Vacio;

            Tarjeta(g, new RectangleF(20, 92, 488, 340), "Salida al juego");
            Segmentos(g, new RectangleF(44, 146, 440, 46), new string[] { "J1 teclado", "Todos Xbox" }, 16, config.Xbox ? 1 : 0,
                      delegate(int n) { PonerSalida(n == 1); });
            Nota(g, config.Xbox ? "Todos los jugadores usan un mando virtual." : "El jugador 1 usa teclado: no hay que configurar nada.", 44, 202, 450);
            Nota(g, Descargas.HayViGEm ? "ViGEmBus ya está instalado para los mandos virtuales." : "Para mandos virtuales instala ViGEmBus (botón de abajo).", 44, 224, 450);
            Tema.Titulo(g, "Mando virtual", 15, Color.White, new RectangleF(44, 268, 300, 24), StringAlignment.Near, 2);
            Segmentos(g, new RectangleF(44, 302, 440, 46), new string[] { "Clone Hero", "Estándar" }, 16, config.Estandar ? 1 : 0,
                      delegate(int n) { PonerMando(n == 1); });
            Nota(g, config.Estandar ? "Como una guitarra de Xbox 360. Asigna los botones en el juego."
                                    : "El acomodo que Clone Hero asigna solo.", 44, 358, 450);

            Tarjeta(g, new RectangleF(532, 92, 488, 340), "Star Power");
            Interruptor(g, 556, 146, 440, "Activar al levantar la guitarra", config.Inclinar, delegate
            {
                config.Inclinar = !config.Inclinar;
                gestor.InclinarActivo = config.Inclinar;
                config.Guardar();
            });
            Nota(g, "Arrastra la marca: más alto pide inclinar más.", 548, 196, 380);
            Tema.Titulo(g, config.Umbral.ToString(), 22, Color.White, new RectangleF(910, 188, 90, 32), StringAlignment.Far, 2);
            BarraAngulo(g, e.Inclinacion);
            Nota(g, e.Conectado ? "Inclina la guitarra: las casillas muestran el ángulo actual." : "Conecta una guitarra para ver el ángulo en vivo.", 548, 290, 450);
            Nota(g, "En el juego, la barra de Star Power debe estar a la mitad.", 548, 314, 450);
            Nota(g, "El botón − de la guitarra también lo activa.", 548, 338, 450);

            Tarjeta(g, new RectangleF(20, 448, 488, 180), "Ahorro de pila");
            Nota(g, "Apagar el control si no se usa:", 44, 498, 420);
            int[] minutos = { 0, 5, 10, 15 };
            Segmentos(g, new RectangleF(44, 528, 440, 44), new string[] { "Nunca", "5 min", "10 min", "15 min" }, 15,
                      Array.IndexOf(minutos, config.Apagado), delegate(int n)
            {
                config.Apagado = minutos[n];
                gestor.MinutosSinUso = minutos[n];
                config.Guardar();
            });
            Nota(g, config.Apagado > 0 ? "También se apaga al cerrar la app, o con + y − 2 segundos." : "Mantén + y − 2 segundos para apagarlo.", 44, 584, 450);

            Tarjeta(g, new RectangleF(532, 448, 488, 180), "Ventana");
            Interruptor(g, 556, 506, 440, "Minimizar a la bandeja", config.Bandeja, delegate { config.Bandeja = !config.Bandeja; config.Guardar(); });
            Nota(g, "Puedes cambiar el tamaño arrastrando las esquinas.", 556, 554, 450);

            Tarjeta(g, new RectangleF(20, 644, 1000, 100), "Descargas");
            bool vigem = Descargas.HayViGEm;
            Tema.Forma(g, Tema.Para(new RectangleF(44, 694, 18, 16), 5), vigem ? Tema.Bien : Color.Orange, 0);
            Tema.Escribir(g, vigem ? "ViGEmBus instalado." : "Falta ViGEmBus (solo para mandos virtuales).", 14, false, Tema.Gris,
                          new RectangleF(70, 690, 370, 24), StringAlignment.Near);
            Nota(g, "WiiGuitar LAGG 1.2 · MIT", 44, 716, 300);
            Boton(g, new RectangleF(446, 680, 196, 44), "ViGEmBus", 15, !vigem, false, delegate { Abrir(Descargas.ViGEm); });
            Boton(g, new RectangleF(654, 680, 168, 44), "Clone Hero", 15, false, false, delegate { Abrir(Descargas.CloneHero); });
            Boton(g, new RectangleF(834, 680, 164, 44), "GitHub", 15, false, false, delegate { Abrir(Descargas.Proyecto); });
        }
    }
}
