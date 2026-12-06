using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace UniversalPlasticGuitar
{
    // Agregar un instrumento en tres etapas: elegir la plataforma, seguir sus pasos de uno en uno y listo
    partial class Ventana
    {
        int tipoNuevo = -1;   // plataforma elegida (Guia.Wii...), o -1 para preguntar
        int pasoGuia;         // paso que se está explicando (0..3)
        float inicioGuia;     // momento en que empezó su animación
        int destino = -1;     // puesto desde el que se pidió agregar
        bool verRegistro;
        Estado[] alEmpezar = new Estado[4]; // lo que ya estaba conectado, para reconocer lo nuevo

        void AbrirAsistente() { AgregarEn(-1); }

        void AgregarEn(int puesto)
        {
            destino = puesto;
            tipoNuevo = -1;
            if (pagina == Conexion) anim.Disparar("pagina");
            IrA(Conexion);
        }

        void ElegirTipo(int tipo)
        {
            tipoNuevo = tipo;
            verRegistro = false;
            for (int i = 0; i < Gestor.Maximo; i++) alEmpezar[i] = De(i);
            IrPaso(0);
            anim.Disparar("pagina");
        }

        void IrPaso(int paso)
        {
            pasoGuia = Math.Max(0, Math.Min(3, paso));
            inicioGuia = anim.Segundos;
            anim.Disparar("paso");
        }

        // jugador que apareció desde que se eligió la plataforma, o -1
        int Recien()
        {
            string origen = tipoNuevo == Guia.Wii ? "Wii" : tipoNuevo == Guia.PlayStation ? "USB" : tipoNuevo == Guia.Xbox360 ? "Xbox" : null;
            if (origen == null) return -1;
            for (int i = 0; i < Gestor.Maximo; i++)
            {
                Estado e = De(i);
                if (e != null && e.Origen == origen && Array.IndexOf(alEmpezar, e) < 0) return i;
            }
            return -1;
        }

        // lo recién conectado se pasa al hueco que se tocó; el primero siempre queda de jugador 1
        void Acomodar()
        {
            if (demo || destino <= 0 || tipoNuevo < 0) return;
            int i = Recien();
            if (i < 0) return;
            if (i != destino && De(destino) == null && De(0) != null && i != 0)
            {
                Dispositivo d = gestor.En(i + 1);
                if (d != null) gestor.Mover(d, destino + 1);
            }
            destino = -1;
        }

        void PaginaConexion(Graphics g)
        {
            anim.Mantener();
            int listo = tipoNuevo < 0 ? -1 : Recien();
            BotonIcono(g, new RectangleF(232, 84, 56, 36), "Anterior", null, tipoNuevo < 0 ? L.T("Volver a mis instrumentos", "Back to my instruments")
                       : L.T("Elegir otra consola", "Pick another console"), false, false,
                       delegate { if (tipoNuevo < 0) IrA(Tocar); else { tipoNuevo = -1; anim.Disparar("pagina"); } });
            Etapas(g, tipoNuevo < 0 ? 0 : listo < 0 ? 1 : 2);
            if (tipoNuevo < 0) Selector(g);
            else if (listo < 0) Pasos(g, tipoNuevo);
            else Conectado(g, listo);
        }

        // elegir consola, conectar y listo: cada etapa con su icono
        void Etapas(Graphics g, int actual)
        {
            string[] iconos = { "Mando", "Enchufe", "Palomita" };
            string[] nombres = { L.T("Elige tu consola", "Pick your console"), L.T("Conéctalo", "Connect it"), L.T("Listo", "Done") };
            for (int i = 0; i < 3; i++)
            {
                RectangleF r = new RectangleF(300 + i * 242, 84, 232, 36);
                bool hecha = i < actual, esta = i == actual;
                Tema.Redonda(g, r, 18, esta ? Color.FromArgb(44, Tema.Marca) : Tema.Panel);
                Tema.Contorno(g, r, 18, esta ? Tema.Marca : hecha ? Color.FromArgb(120, Tema.Bien) : Tema.Linea, 1);
                Iconos.Dibujar(g, hecha ? "Palomita" : iconos[i], r.X + r.Width / 2, r.Y + 18, 22, hecha ? Tema.Bien : esta ? Color.White : Tema.Tenue);
                Ayuda(r, nombres[i]);
            }
        }

        // ---------- 1. ¿qué vas a conectar? ----------
        void Selector(Graphics g)
        {
            for (int i = 0; i < Guia.Tipos; i++)
            {
                int tipo = i;
                RectangleF zona = new RectangleF(232 + (i % 2) * 398, 132 + (i / 2) * 308, 386, 298);
                float h = Sobre(zona);
                RectangleF r = zona;
                r.Offset(0, -4 * h);
                Tema.Redonda(g, r, 14, Tema.Mezcla(Tema.Panel, Tema.Control, h * 0.7f));
                Tema.Contorno(g, r, 14, Tema.Mezcla(Tema.Linea, Tema.Marca, h), 1 + h);
                Logos.Dibujar(g, tipo, new RectangleF(r.X + 10, r.Y + 10, r.Width - 20, 138), h);
                Logos.DibujarJuegos(g, tipo, new RectangleF(r.X + 10, r.Y + 156, r.Width - 20, 94));
                Conexiones(g, tipo, r.X + 28, r.Y + 274);
                Iconos.Dibujar(g, "Siguiente", r.Right - 28, r.Y + 274, 28, Tema.Mezcla(Tema.Tenue, Tema.RojoClaro, h));
                Destello(g, zona, 14);
                Ayuda(new RectangleF(zona.X + 10, zona.Y + 156, zona.Width - 20, 94), Logos.NombresJuegos(tipo));
                Ayuda(new RectangleF(zona.X + 10, zona.Y + 258, 200, 32), Guia.Como(tipo));
                Agregar(zona, delegate { ElegirTipo(tipo); });
            }
        }

        // por dónde se conecta cada consola
        static void Conexiones(Graphics g, int tipo, float x, float y)
        {
            string[] iconos = tipo == Guia.Wii ? new string[] { "Bluetooth" } : tipo == Guia.PlayStation ? new string[] { "Usb" }
                            : tipo == Guia.Xbox360 ? new string[] { "Receptor", "Usb" } : new string[] { "Receptor" };
            foreach (string icono in iconos)
            {
                Iconos.Dibujar(g, icono, x, y, 22, Tema.Gris);
                x += 30;
            }
            string palabra = tipo == Guia.Wii ? "Bluetooth" : tipo == Guia.PlayStation ? "USB"
                           : tipo == Guia.Xbox360 ? L.T("Receptor o cable", "Receiver or cable") : L.T("Adaptador", "Adapter");
            Tema.Escribir(g, palabra, 13, false, Tema.Tenue, new RectangleF(x - 10, y - 12, 190, 24), StringAlignment.Near);
        }

        // ---------- 2. los pasos, de uno en uno ----------
        void Pasos(Graphics g, int tipo)
        {
            // mientras se busca un control de Wii se muestra el botón rojo
            if (tipo == Guia.Wii && enlazando && pasoGuia < 2) IrPaso(2);

            Tarjeta(g, new RectangleF(232, 132, 784, 608), null);
            RectangleF marca = new RectangleF(248, 148, 100, 50);
            Logos.Dibujar(g, tipo, marca, 0);
            Ayuda(marca, Guia.Nombre(tipo) + " · " + Logos.NombresJuegos(tipo));

            RectangleF escena = new RectangleF(357, 148, 534, 400);
            float dura = (pasoGuia == 3 ? Guia.Duracion : Guia.Inicio(pasoGuia + 1)) - Guia.Inicio(pasoGuia);
            float t = Guia.Inicio(pasoGuia) + (anim.Activo ? Math.Max(0, anim.Segundos - inicioGuia) % dura : 1.8f);
            if (verRegistro) Consola(g, escena);
            else
            {
                Guia.Dibujar(g, escena, t, tipo);
                Ayuda(escena, Guia.Pasos(tipo)[pasoGuia]);
            }

            bool conAccion = tipo == Guia.Wii && pasoGuia > 0 || tipo == Guia.XboxOne && pasoGuia == 0;
            if (pasoGuia > 0) Redondel(g, 290, 348, "Anterior", L.T("Paso anterior", "Previous step"), false, delegate { IrPaso(pasoGuia - 1); });
            if (pasoGuia < 3) Redondel(g, 958, 348, "Siguiente", L.T("Paso siguiente", "Next step"), !conAccion, delegate { IrPaso(pasoGuia + 1); });
            else if (tipo == Guia.XboxOne) Redondel(g, 958, 348, "Jugar", L.T("Jugar", "Play"), true, delegate { IrA(Jugar); });

            for (int i = 0; i < 4; i++)
            {
                int n = i;
                RectangleF r = new RectangleF(546 + i * 40, 556, 36, 22);
                float a = anim.Hacia("punto" + i, pasoGuia == i ? 1 : 0, 14);
                Tema.Redonda(g, new RectangleF(r.X + 8 - 6 * a, r.Y + 7, 20 + 12 * a, 8), 4,
                             Tema.Mezcla(i < pasoGuia ? Tema.RojoOscuro : Tema.Control, Tema.Marca, Math.Max(a, Sobre(r))));
                Agregar(r, delegate { IrPaso(n); });
            }

            if (tipo == Guia.Wii && pasoGuia > 0)
                BotonIcono(g, new RectangleF(474, 596, 300, 56), "Bluetooth", enlazando ? L.T("Buscando", "Searching") + new string('.', (int)(anim.Segundos * 3) % 4)
                           : L.T("Enlazar", "Pair"), L.T("Enlazar el control de Wii", "Pair the Wii Remote"), true, enlazando, Enlazar);
            else if (tipo == Guia.XboxOne && pasoGuia == 0)
            {
                BotonIcono(g, new RectangleF(366, 598, 296, 52), Drivers.HayMapeador ? "Palomita" : "Descargar", "RB4InstrumentMapper",
                           Drivers.HayMapeador ? L.T("Instalado", "Installed") : L.T("Instalar (viene incluido)", "Install (included)"),
                           !Drivers.HayMapeador, false, delegate { InstalarDriver(Drivers.Mapeador); });
                BotonIcono(g, new RectangleF(674, 598, 208, 52), HayViGEm ? "Palomita" : "Descargar", "ViGEmBus",
                           HayViGEm ? L.T("Instalado", "Installed") : L.T("Instalar (viene incluido)", "Install (included)"),
                           !HayViGEm, false, delegate { InstalarDriver(Drivers.ViGEm); });
            }

            PieDeEspera(g, tipo);
        }

        // botón redondo a los lados de la animación
        void Redondel(Graphics g, float x, float y, string icono, string ayuda, bool principal, Action accion)
        {
            RectangleF r = new RectangleF(x - 32, y - 32, 64, 64);
            float h = Sobre(r);
            Tema.Circulo(g, x, y, 31, principal ? Tema.Mezcla(Tema.Marca, Color.FromArgb(226, 36, 66), h) : Tema.Mezcla(Tema.Control, Color.FromArgb(52, 59, 66), h));
            Destello(g, r, 32);
            Iconos.Dibujar(g, icono, x, y, icono == "Jugar" ? 34 : 42, Color.White);
            Ayuda(r, ayuda);
            Agregar(r, accion);
        }

        // franja de abajo: se está esperando el instrumento, y el registro si se quiere ver
        void PieDeEspera(Graphics g, int tipo)
        {
            using (Pen p = new Pen(Tema.Linea, 1)) g.DrawLine(p, 252, 672, 996, 672);
            bool buscando = tipo == Guia.Wii && enlazando && mensajes.Count > 0 && mensajes[mensajes.Count - 1].Length > 11;
            float x = buscando ? 278 : 624;
            if (tipo == Guia.XboxOne)
            {
                Iconos.Dibujar(g, "Alerta", x, 707, 28, Tema.Aviso);
                Ayuda(new RectangleF(x - 30, 684, 60, 46), L.T("Xbox One se prueba en el juego: Windows no deja que esta app la lea.",
                                                               "Xbox One is tested in the game: Windows does not let this app read it."));
            }
            else
            {
                float p1 = anim.Activo ? anim.Segundos % 1.6f / 1.6f : 0.4f;
                Tema.Aro(g, x, 707, 16 + 12 * p1, Color.FromArgb((int)(220 * (1 - p1)), Tema.Cian), 1.8f);
                Iconos.Dibujar(g, "Guitarra", x, 707, 24, Tema.Cian);
                if (!buscando) Ayuda(new RectangleF(x - 30, 684, 60, 46), L.T("Esperando el instrumento: aquí aparece solo.", "Waiting for the instrument: it shows up here."));
            }
            if (buscando) // lo que va diciendo el enlace, para saber si algo falla
                Tema.Parrafo(g, mensajes[mensajes.Count - 1].Substring(11), 12.5f, Tema.Gris, new RectangleF(316, 686, 550, 42));
            if (tipo == Guia.Wii)
                BotonIcono(g, new RectangleF(880, 689, 52, 38), "Basura", null, L.T("Borrar los enlaces y empezar de cero", "Remove pairings and start over"), false, false, BorrarEnlaces);
            BotonIcono(g, new RectangleF(944, 689, 52, 38), "Registro", null, verRegistro ? L.T("Ver los pasos", "Show the steps") : L.T("Ver el registro", "Show the log"),
                       verRegistro, false, delegate { verRegistro = !verRegistro; });
        }

        // ---------- 3. listo ----------
        void Conectado(Graphics g, int cual)
        {
            Estado e = De(cual);
            Tarjeta(g, new RectangleF(232, 132, 784, 608), null);
            float entra = anim.Pulso("conecta" + cual, 0.7f);
            if (entra >= 0) Tema.Aro(g, 624, 196, 36 + 60 * entra, Color.FromArgb((int)(200 * (1 - entra)), Tema.Bien), 3);
            Palomita(g, 624, 196, 36 * (entra >= 0 ? Math.Max(0.15f, Animador.Suave(entra)) : 1), Tema.Bien);
            Tema.Titulo(g, L.T("¡Conectado!", "Connected!"), 28, Tema.Bien, new RectangleF(232, 240, 784, 40), StringAlignment.Center);
            Ficha(g, new RectangleF(563, 288, 34, 34), cual, Tema.Marca, Color.White);
            Iconos.Dibujar(g, IconoDe(e), 628, 305, 34, Tema.Texto);
            Iconos.Dibujar(g, IconoOrigen(e.Origen), 674, 305, 24, Tema.Gris);
            Ayuda(new RectangleF(558, 284, 132, 42), Nombre(e) + L.T(" · jugador ", " · player ") + (cual + 1) + " · " + e.Origen);

            RectangleF escena = new RectangleF(300, 336, 648, 296);
            Dibujo.Foco(g, escena);
            if (e.Tipo != Instrumento.Ninguno)
                Instrumento_(g, e, cual, escena, 624, 480, 0.68f, Etiquetas(e, !config.Xbox && cual == 0, false));

            BotonIcono(g, new RectangleF(252, 660, 190, 56), "Probar", L.T("Probar", "Test"), L.T("Probar los botones", "Test the buttons"), false, false,
                       delegate { elegido = cual; IrA(Probar); });
            BotonIcono(g, new RectangleF(454, 660, 90, 56), "Mas", null, L.T("Agregar otro", "Add another"), false, false, AbrirAsistente);
            BotonIcono(g, new RectangleF(556, 660, 90, 56), "Cuadricula", null, L.T("Ver mis 4 jugadores", "See all 4 players"), false, false, delegate { IrA(Tocar); });
            BotonIcono(g, new RectangleF(658, 660, 338, 56), "Jugar", L.T("Jugar", "Play"), null, true, false, delegate { elegido = cual; IrA(Jugar); });
        }

        // registro de lo que va pasando
        void Consola(Graphics g, RectangleF r)
        {
            Tarjeta(g, r, L.T("Registro", "Log"));
            RectangleF caja = new RectangleF(r.X + 14, r.Y + 48, r.Width - 28, r.Height - 62);
            Tema.Redonda(g, caja, 8, Tema.Fondo);

            GraphicsState antes = g.Save();
            g.SetClip(RectangleF.Inflate(caja, -4, -4), CombineMode.Intersect);
            float nuevo = anim.Pulso("mensaje", 0.35f);
            float falta = nuevo >= 0 ? 1 - Animador.Suave(nuevo) : 0;
            using (Font f = new Font("Consolas", 12, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                float y = caja.Bottom - 8 + 22 * falta;
                for (int i = mensajes.Count - 1; i >= 0 && y > caja.Y; i--)
                {
                    string m = mensajes[i];
                    string hora = m.Length > 11 ? m.Substring(0, 8) : "";
                    string texto = m.Length > 11 ? m.Substring(11) : m;
                    float alto = g.MeasureString(texto, f, (int)caja.Width - 80).Height;
                    y -= alto + 8;
                    bool ultimo = i == mensajes.Count - 1;
                    Color c = ultimo ? Color.White : Tema.Gris;
                    if (texto.StartsWith("¡") || texto.Contains("detectada") || texto.Contains("detected") || texto.EndsWith("paired!")) c = Tema.Bien;
                    else if (texto.Contains("No ") || texto.Contains("no pude") || texto.Contains("ould not") || texto.Contains("rror")
                             || texto.Contains("perdió") || texto.Contains("lost")) c = Tema.RojoClaro;
                    if (ultimo) c = Color.FromArgb((int)(255 * (1 - falta)), c);
                    using (SolidBrush b = new SolidBrush(Tema.Tenue)) g.DrawString(hora, f, b, caja.X + 8, y);
                    using (SolidBrush b = new SolidBrush(c)) g.DrawString(texto, f, b, new RectangleF(caja.X + 70, y, caja.Width - 78, alto + 2));
                }
            }
            g.Restore(antes);
        }
    }
}
