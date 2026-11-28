using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace WiiGuitarLAGG
{
    // Hilo que habla con el control de Wii y manda lo que toca la guitarra al juego
    class Puente
    {
        public readonly Estado E = new Estado();
        public readonly Teclado Teclas;
        public volatile bool InclinarActivo;
        public volatile int Umbral = 18;

        readonly object candado = new object();
        readonly Action<string> log;
        MandoXbox xbox;
        bool usarXbox;
        volatile bool salir;
        volatile int jugador = 1;
        volatile bool pedirLuz, pedirVibrar, pedirCalibrar;
        Thread hilo;
        FileStream escritor; // conexión aparte: en .NET Framework una lectura pendiente frena las escrituras del mismo FileStream
        int whammyMin = 255, whammyMax = 0;
        int centroX = 32, centroY = 32;
        double suave;

        public Puente(Teclado teclado, Action<string> log) { Teclas = teclado; this.log = log; }

        public int Jugador
        {
            get { return jugador; }
            set { jugador = Math.Max(1, Math.Min(4, value)); pedirLuz = true; }
        }

        public void Vibrar() { pedirVibrar = true; }
        public void Calibrar() { pedirCalibrar = true; }

        public void Iniciar() { hilo = new Thread(Ciclo); hilo.IsBackground = true; hilo.Start(); }

        public void Detener()
        {
            salir = true;
            if (hilo != null) hilo.Join(1500);
            E.Soltar();
            Enviar();
            Teclas.Soltar();
            if (xbox != null) xbox.Dispose();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static MandoXbox CrearXbox() { return new MandoXbox(); }

        public bool CambiarSalida(bool aXbox)
        {
            lock (candado)
            {
                if (aXbox == usarXbox) return true;
                try
                {
                    if (aXbox)
                    {
                        if (xbox == null) xbox = CrearXbox();
                        Teclas.Soltar();
                        xbox.Activar(true);
                    }
                    else xbox.Activar(false);
                    usarXbox = aXbox;
                    log(aXbox ? "Salida: mando Xbox virtual." : "Salida: teclado.");
                    return true;
                }
                catch (Exception ex)
                {
                    log("No pude usar el mando Xbox (¿instalaste ViGEmBus?): " + ex.GetBaseException().Message);
                    return false;
                }
            }
        }

        void Enviar()
        {
            lock (candado)
            {
                try { if (usarXbox) xbox.Enviar(E); else Teclas.Aplicar(E); }
                catch (Exception ex) { log("Error al enviar: " + ex.Message); }
            }
        }

        void Ciclo()
        {
            while (!salir)
            {
                try
                {
                    foreach (string path in Hid.Wiimotes())
                    {
                        if (salir) break;
                        Atender(path);
                    }
                }
                catch (Exception ex) { log("Se perdió la conexión: " + ex.GetBaseException().Message); }
                bool estaba = E.Conectado;
                E.Conectado = false; E.Guitarra = false; E.Bateria = -1; E.Soltar(); Enviar();
                if (estaba) log("Control desconectado. Presiona un botón o usa Enlazar control.");
                Thread.Sleep(700);
            }
        }

        void Escribir(params byte[] datos)
        {
            byte[] r = new byte[22];
            Array.Copy(datos, r, datos.Length);
            if (!escritor.WriteAsync(r, 0, r.Length).Wait(1500)) throw new IOException("el control no acepta órdenes");
        }

        byte Luz() { return (byte)(0x10 << (jugador - 1)); }

        void ModoReporte() { Escribir(0x12, 0x04, 0x35); } // continuo: botones + acelerómetro + extensión

        void IniciarGuitarra()
        {
            Escribir(0x16, 0x04, 0xA4, 0x00, 0xF0, 0x01, 0x55); Thread.Sleep(100);
            Escribir(0x16, 0x04, 0xA4, 0x00, 0xFB, 0x01, 0x00); Thread.Sleep(100);
            Escribir(0x11, Luz());
            ModoReporte();
            whammyMin = 255; whammyMax = 0;
        }

        void Atender(string path)
        {
            SafeFileHandle h = Hid.Abrir(path);
            SafeFileHandle h2 = Hid.Abrir(path);
            if (h.IsInvalid || h2.IsInvalid) { h.Dispose(); h2.Dispose(); return; }
            using (FileStream lector = new FileStream(h, FileAccess.ReadWrite, 22, true))
            using (escritor = new FileStream(h2, FileAccess.ReadWrite, 22, true))
            {
                byte[] buf = new byte[22];
                var lectura = lector.ReadAsync(buf, 0, buf.Length);
                try { Escribir(0x15, 0x00); } catch (Exception) { return; } // enlace viejo sin control: no responde
                Stopwatch sinDatos = Stopwatch.StartNew();
                Stopwatch estado = Stopwatch.StartNew();
                Stopwatch reinicio = Stopwatch.StartNew();
                Stopwatch vibrando = new Stopwatch();
                int vacios = 0;

                while (!salir)
                {
                    if (lectura.Wait(100))
                    {
                        if (lectura.Result <= 0) return;
                        byte[] b = (byte[])buf.Clone();
                        lectura = lector.ReadAsync(buf, 0, buf.Length);
                        sinDatos.Restart();

                        if (!E.Conectado) { E.Conectado = true; log("Control conectado."); IniciarGuitarra(); }

                        if (b[0] == 0x20) // estado: extensión y pila
                        {
                            bool hay = (b[3] & 0x02) != 0;
                            E.Bateria = Math.Min(100, b[6] * 100 / 200);
                            if (hay != E.Guitarra)
                            {
                                E.Guitarra = hay;
                                log(hay ? "Guitarra detectada." : "Sin guitarra: conéctala al control.");
                                if (hay) IniciarGuitarra(); else { E.Soltar(); Enviar(); }
                            }
                            ModoReporte();
                        }
                        else if (b[0] == 0x35)
                        {
                            bool vacio = (b[6] == 0xFF && b[7] == 0xFF && b[10] == 0xFF && b[11] == 0xFF)
                                      || (b[6] == 0 && b[10] == 0 && b[11] == 0);
                            if (vacio)
                            {
                                if (E.Guitarra && ++vacios > 50 && reinicio.Elapsed.TotalSeconds > 1) { IniciarGuitarra(); reinicio.Restart(); vacios = 0; }
                            }
                            else
                            {
                                vacios = 0;
                                if (!E.Guitarra) { E.Guitarra = true; log("Guitarra detectada."); }
                                Leer(b);
                                Enviar();
                            }
                        }
                    }
                    if (sinDatos.ElapsedMilliseconds > 2500) return;
                    if (!E.Conectado) continue;

                    if (pedirLuz) { pedirLuz = false; Escribir(0x11, Luz()); }
                    if (pedirVibrar) { pedirVibrar = false; Escribir(0x11, (byte)(Luz() | 1)); vibrando.Restart(); }
                    if (vibrando.IsRunning && vibrando.ElapsedMilliseconds > 500) { vibrando.Reset(); Escribir(0x11, Luz()); }
                    if (estado.Elapsed.TotalSeconds > 5 && !vibrando.IsRunning) { Escribir(0x15, 0x00); estado.Restart(); }
                }
            }
        }

        static int Limitar(int v) { return Math.Max(0, Math.Min(63, v)); }

        void Leer(byte[] b)
        {
            // b[1..2] botones del control, b[3..5] acelerómetro, b[6..11] guitarra
            int sx = b[6] & 0x3F, sy = b[7] & 0x3F;
            int w = b[9] & 0x1F;

            if (pedirCalibrar)
            {
                pedirCalibrar = false;
                centroX = sx; centroY = sy;
                whammyMin = whammyMax = w;
                log("Calibrado: suelta el joystick y la palanca era el punto de reposo.");
            }

            E.StickX = Limitar(sx - centroX + 32);
            E.StickY = Limitar(sy - centroY + 32);
            if (w < whammyMin) whammyMin = w;
            if (w > whammyMax) whammyMax = w;
            int rango = Math.Max(whammyMax - whammyMin, 9);
            int pct = (w - whammyMin) * 100 / rango;
            E.Whammy = pct < 12 ? 0 : Math.Min(100, pct);

            int x = b[10], y = b[11]; // 0 = presionado
            // en algunas guitarras + y − llegan como botones del propio control (b[1], b[2]; 1 = presionado)
            E.Mas = (x & 0x04) == 0 || (b[1] & 0x10) != 0;
            E.Menos = (x & 0x10) == 0 || (b[2] & 0x10) != 0;
            E.Abajo = (x & 0x40) == 0;
            E.Arriba = (y & 0x01) == 0;
            E.Amarillo = (y & 0x08) == 0;
            E.Verde = (y & 0x10) == 0;
            E.Azul = (y & 0x20) == 0;
            E.Rojo = (y & 0x40) == 0;
            E.Naranja = (y & 0x80) == 0;

            suave = suave * 0.88 + Math.Abs(b[4] - 128) * 0.12;
            E.Inclinacion = (int)Math.Round(suave);
            E.Inclinada = InclinarActivo && E.Inclinacion >= Umbral;
        }
    }
}
