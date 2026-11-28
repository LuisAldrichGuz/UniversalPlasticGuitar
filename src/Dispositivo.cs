using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace WiiGuitarLAGG
{
    // Un control de Wii con su instrumento: habla con él y manda lo que se toca al juego
    class Dispositivo
    {
        public readonly Estado E = new Estado();
        public readonly string Ruta;
        public volatile int Jugador; // 1..4; 0 mientras no responde

        readonly Gestor gestor;
        readonly object candado = new object();
        MandoXbox xbox;
        bool xboxFallo, usaTeclado, apagadoAdrede;
        volatile bool salir, pedirLuz, pedirVibrar, pedirCalibrar, pedirApagar;
        Thread hilo;
        FileStream escritor; // conexión aparte: en .NET Framework una lectura pendiente frena las escrituras del mismo FileStream
        public readonly Stopwatch Edad = Stopwatch.StartNew(); // para abandonar los que nunca responden
        int whammyMin = 255, whammyMax = 0;
        int centroX = 32, centroY = 32;
        double suave;
        bool arriba;                                   // la guitarra está levantada
        readonly Stopwatch pulso = new Stopwatch();    // toque de Star Power al levantarla
        readonly Stopwatch sinUso = new Stopwatch();
        int botonesAntes, whammyAntes, stickXAntes = 32, stickYAntes = 32;

        public Dispositivo(Gestor gestor, string ruta) { this.gestor = gestor; Ruta = ruta; }

        public void Vibrar() { pedirVibrar = true; }
        public void Calibrar() { pedirCalibrar = true; }
        public void Apagar() { pedirApagar = true; }
        public void ActualizarLuz() { pedirLuz = true; }

        public void Iniciar() { hilo = new Thread(Correr); hilo.IsBackground = true; hilo.Start(); }
        public void PedirSalida() { salir = true; }
        public void Esperar() { if (hilo != null) hilo.Join(1500); }

        void Log(string s) { gestor.Log("J" + Jugador + ": " + s); }

        void Correr()
        {
            try { Atender(); }
            catch (Exception ex) { if (Jugador > 0) Log("se perdió la conexión: " + ex.GetBaseException().Message.Trim()); }
            finally
            {
                bool estaba = E.Conectado;
                E.Conectado = false;
                E.Soltar();
                CerrarSalidas();
                if (estaba) Log(apagadoAdrede ? "control apagado. Para volver: Enlazar control y botón rojo."
                                              : "control desconectado.");
                gestor.Liberar(this);
            }
        }

        // ---------- salidas ----------
        [MethodImpl(MethodImplOptions.NoInlining)]
        static MandoXbox CrearXbox() { return new MandoXbox(); }

        void Enviar()
        {
            lock (candado)
            {
                try
                {
                    if (!gestor.SoloXbox && Jugador == 1) // Clone Hero solo deja el teclado al jugador 1
                    {
                        if (xbox != null) { xbox.Dispose(); xbox = null; }
                        usaTeclado = true;
                        xboxFallo = false; // si luego cambia a mando, se vuelve a intentar
                        gestor.Teclas.Aplicar(E);
                        return;
                    }
                    if (usaTeclado) { gestor.Teclas.Soltar(); usaTeclado = false; }
                    if (xbox == null && !xboxFallo)
                    {
                        try
                        {
                            xbox = CrearXbox();
                            xbox.Activar(true);
                            Log("mando virtual creado.");
                        }
                        catch (Exception ex)
                        {
                            xbox = null;
                            xboxFallo = true;
                            Log("no pude crear el mando virtual (¿instalaste ViGEmBus?): " + ex.GetBaseException().Message);
                            Log("Descárgalo de " + Descargas.ViGEm);
                        }
                    }
                    if (xbox != null) xbox.Enviar(E, gestor.MandoEstandar);
                }
                catch (Exception ex) { Log("error al enviar: " + ex.Message); }
            }
        }

        void CerrarSalidas()
        {
            lock (candado)
            {
                if (usaTeclado) { gestor.Teclas.Soltar(); usaTeclado = false; }
                if (xbox != null) { xbox.Dispose(); xbox = null; }
            }
        }

        // ---------- protocolo del control ----------
        void Escribir(params byte[] datos)
        {
            byte[] r = new byte[22];
            Array.Copy(datos, r, datos.Length);
            if (!escritor.WriteAsync(r, 0, r.Length).Wait(1500)) throw new IOException("el control no acepta órdenes");
        }

        byte Luz() { return (byte)(0x10 << (Math.Max(1, Jugador) - 1)); }

        void ModoReporte() { Escribir(0x12, 0x04, 0x35); } // continuo: botones + acelerómetro + extensión

        void PreguntarTipo() { Escribir(0x17, 0x04, 0xA4, 0x00, 0xFA, 0x00, 0x06); }

        void IniciarExtension()
        {
            Escribir(0x16, 0x04, 0xA4, 0x00, 0xF0, 0x01, 0x55); Thread.Sleep(60);
            Escribir(0x16, 0x04, 0xA4, 0x00, 0xFB, 0x01, 0x00); Thread.Sleep(60);
            Escribir(0x11, Luz());
            ModoReporte();
            PreguntarTipo();
            whammyMin = 255; whammyMax = 0;
        }

        void PonerTipo(Instrumento tipo)
        {
            if (E.Tipo == tipo) return;
            E.Soltar();
            E.Tipo = tipo;
            if (tipo == Instrumento.Guitarra) Log("guitarra detectada.");
            else if (tipo == Instrumento.Bateria) Log("batería detectada.");
            else if (tipo == Instrumento.NoSoportado) Log("ese accesorio no es guitarra ni batería.");
            Enviar();
        }

        // respuesta con el identificador del accesorio: xx 00 A4 20 01 03 (00 guitarra, 01 batería)
        void LeerTipo(byte[] b)
        {
            if ((b[3] & 0x0F) != 0 || b[4] != 0x00 || b[5] != 0xFA || b[8] != 0xA4) return;
            bool instrumento = b[10] == 0x01 && b[11] == 0x03;
            if (instrumento && b[6] == 0x00) PonerTipo(Instrumento.Guitarra);
            else if (instrumento && b[6] == 0x01) PonerTipo(Instrumento.Bateria);
            else PonerTipo(Instrumento.NoSoportado);
        }

        void Atender()
        {
            SafeFileHandle h = Hid.Abrir(Ruta);
            SafeFileHandle h2 = Hid.Abrir(Ruta);
            if (h.IsInvalid || h2.IsInvalid) { h.Dispose(); h2.Dispose(); return; }
            using (FileStream lector = new FileStream(h, FileAccess.ReadWrite, 22, true))
            using (escritor = new FileStream(h2, FileAccess.ReadWrite, 22, true))
            {
                byte[] buf = new byte[22];
                var lectura = lector.ReadAsync(buf, 0, buf.Length);
                // luz, estado y modo de lectura: un enlace viejo sin control no responde
                try { Escribir(0x11, 0x10); Escribir(0x15, 0x00); Escribir(0x12, 0x04, 0x35); }
                catch (Exception) { return; }
                Stopwatch sinDatos = Stopwatch.StartNew();
                Stopwatch estado = Stopwatch.StartNew();
                Stopwatch reinicio = Stopwatch.StartNew();
                Stopwatch pregunta = Stopwatch.StartNew();
                Stopwatch vibrando = new Stopwatch();
                Stopwatch atajoApagar = new Stopwatch(); // + y − juntos
                bool extension = false, hayDatos = false, pareceBateria = false;
                int vacios = 0, preguntas = 0;

                while (!salir)
                {
                    if (lectura.Wait(100))
                    {
                        if (lectura.Result <= 0) return;
                        byte[] b = (byte[])buf.Clone();
                        lectura = lector.ReadAsync(buf, 0, buf.Length);
                        sinDatos.Restart();

                        if (!E.Conectado)
                        {
                            if (!gestor.Ocupar(this)) return;
                            E.Conectado = true;
                            sinUso.Restart();
                            Log("control conectado.");
                            IniciarExtension();
                            extension = true;
                        }

                        if (b[0] == 0x20) // estado: accesorio y pila
                        {
                            bool hay = (b[3] & 0x02) != 0;
                            E.Bateria = Math.Min(100, b[6] * 100 / 200);
                            if (hay != extension)
                            {
                                extension = hay;
                                E.Tipo = Instrumento.Ninguno; E.Soltar(); preguntas = 0; hayDatos = false;
                                if (hay) IniciarExtension();
                                else { Log("sin instrumento: conéctalo al control."); Enviar(); }
                            }
                            ModoReporte();
                        }
                        else if (b[0] == 0x21) LeerTipo(b);
                        else if (b[0] == 0x35)
                        {
                            bool vacio = (b[6] == 0xFF && b[7] == 0xFF && b[10] == 0xFF && b[11] == 0xFF)
                                      || (b[6] == 0 && b[10] == 0 && b[11] == 0);
                            if (vacio)
                            {
                                if (extension && ++vacios > 50 && reinicio.Elapsed.TotalSeconds > 1) { IniciarExtension(); reinicio.Restart(); vacios = 0; }
                            }
                            else
                            {
                                vacios = 0;
                                extension = true;
                                hayDatos = true;
                                // guitarra: barra táctil y whammy usan solo 5 bits. Batería: en reposo manda FF FF
                                pareceBateria = (b[8] & 0xE0) != 0 && (b[9] & 0xE0) != 0;
                                if (E.Tipo == Instrumento.Guitarra) { LeerGuitarra(b); Enviar(); }
                                else if (E.Tipo == Instrumento.Bateria) { LeerBateria(b); Enviar(); }
                            }
                            RevisarUso(b);
                        }
                    }
                    if (sinDatos.ElapsedMilliseconds > 2500) return;
                    if (!E.Conectado) continue;

                    // insistir hasta saber qué instrumento es
                    if (extension && E.Tipo == Instrumento.Ninguno && pregunta.ElapsedMilliseconds > 600)
                    {
                        pregunta.Restart();
                        // algunos controles no contestan: entonces se deduce por la forma de los datos
                        if (++preguntas > 2 && hayDatos) PonerTipo(pareceBateria ? Instrumento.Bateria : Instrumento.Guitarra);
                        else PreguntarTipo();
                    }

                    if (!(E.Mas && E.Menos)) atajoApagar.Reset();
                    else if (!atajoApagar.IsRunning) atajoApagar.Start();
                    else if (atajoApagar.ElapsedMilliseconds >= 2000) { atajoApagar.Reset(); pedirApagar = true; }

                    int limite = gestor.MinutosSinUso;
                    bool dormido = limite > 0 && sinUso.Elapsed.TotalMinutes >= limite;
                    if (pedirApagar || dormido)
                    {
                        pedirApagar = false;
                        if (dormido) Log("sin uso por " + limite + " min: apagando para ahorrar pila.");
                        if (Bluetooth.Apagar(Hid.Direccion(Ruta))) { apagadoAdrede = true; return; }
                        Log("no pude apagarlo. Mantén presionado el botón de encendido del control.");
                        sinUso.Restart();
                    }

                    if (pedirLuz) { pedirLuz = false; Escribir(0x11, Luz()); }
                    if (pedirVibrar) { pedirVibrar = false; Escribir(0x11, (byte)(Luz() | 1)); vibrando.Restart(); }
                    if (vibrando.IsRunning && vibrando.ElapsedMilliseconds > 500) { vibrando.Reset(); Escribir(0x11, Luz()); }
                    if (estado.Elapsed.TotalSeconds > 5 && !vibrando.IsRunning) { Escribir(0x15, 0x00); estado.Restart(); }
                }
            }
        }

        // cuenta como uso cualquier botón, golpe, whammy o joystick (no la inclinación)
        void RevisarUso(byte[] b)
        {
            int botones = (b[1] & 0x1F) | (b[2] & 0x9F) << 8;
            bool[] tocados = { E.Verde, E.Rojo, E.Amarillo, E.Azul, E.Naranja, E.Pedal, E.Arriba, E.Abajo, E.Mas, E.Menos };
            for (int i = 0; i < tocados.Length; i++) if (tocados[i]) botones |= 1 << (16 + i);
            if (botones != botonesAntes || Math.Abs(E.Whammy - whammyAntes) > 25
                || Math.Abs(E.StickX - stickXAntes) > 8 || Math.Abs(E.StickY - stickYAntes) > 8)
            {
                botonesAntes = botones; whammyAntes = E.Whammy; stickXAntes = E.StickX; stickYAntes = E.StickY;
                sinUso.Restart();
            }
        }

        static int Limitar(int v) { return Math.Max(0, Math.Min(63, v)); }

        // joystick y botones + / −, iguales en guitarra y batería. b[6..11] son los datos del instrumento
        void LeerComun(byte[] b)
        {
            int sx = b[6] & 0x3F, sy = b[7] & 0x3F;
            if (pedirCalibrar)
            {
                pedirCalibrar = false;
                centroX = sx; centroY = sy;
                whammyMin = whammyMax = b[9] & 0x1F;
                Log("calibrado con la posición actual.");
            }
            E.StickX = Limitar(sx - centroX + 32);
            E.StickY = Limitar(sy - centroY + 32);
            // en algunos instrumentos + y − llegan como botones del propio control (b[1], b[2]; 1 = presionado)
            E.Mas = (b[10] & 0x04) == 0 || (b[1] & 0x10) != 0;
            E.Menos = (b[10] & 0x10) == 0 || (b[2] & 0x10) != 0;
        }

        void LeerGuitarra(byte[] b)
        {
            LeerComun(b);
            int w = b[9] & 0x1F;
            if (w < whammyMin) whammyMin = w;
            if (w > whammyMax) whammyMax = w;
            int rango = Math.Max(whammyMax - whammyMin, 9);
            int pct = (w - whammyMin) * 100 / rango;
            E.Whammy = pct < 12 ? 0 : Math.Min(100, pct);

            int x = b[10], y = b[11]; // 0 = presionado
            E.Abajo = (x & 0x40) == 0;
            E.Arriba = (y & 0x01) == 0;
            E.Amarillo = (y & 0x08) == 0;
            E.Verde = (y & 0x10) == 0;
            E.Azul = (y & 0x20) == 0;
            E.Rojo = (y & 0x40) == 0;
            E.Naranja = (y & 0x80) == 0;

            suave = suave * 0.88 + Math.Abs(b[4] - 128) * 0.12; // b[3..5] acelerómetro
            E.Inclinacion = (int)Math.Round(suave);

            // un solo toque cada vez que se levanta; con margen para que no rebote en el límite
            bool ahora = gestor.InclinarActivo && E.Inclinacion >= gestor.Umbral - (arriba ? 3 : 0);
            if (ahora && !arriba) pulso.Restart();
            arriba = ahora;
            E.Inclinada = pulso.IsRunning && pulso.ElapsedMilliseconds < 350;
        }

        // Batería de Guitar Hero World Tour (formato documentado en WiiBrew)
        void LeerBateria(byte[] b)
        {
            LeerComun(b);
            int y = b[11]; // 0 = golpeado
            E.Pedal = (y & 0x04) == 0;
            E.Azul = (y & 0x08) == 0;
            E.Verde = (y & 0x10) == 0;
            E.Amarillo = (y & 0x20) == 0;
            E.Rojo = (y & 0x40) == 0;
            E.Naranja = (y & 0x80) == 0;
            bool[] ahora = { E.Verde, E.Rojo, E.Amarillo, E.Azul, E.Naranja, E.Pedal };
            for (int i = 0; i < ahora.Length; i++) if (ahora[i]) E.Golpe(i);
        }
    }
}
