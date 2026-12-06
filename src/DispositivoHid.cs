using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace UniversalPlasticGuitar
{
    // Instrumento de PlayStation, Wii (con receptor) o Santroller conectado por USB como dispositivo HID.
    // Usa el controlador normal de Windows: no hay que cambiar drivers.
    class DispositivoHid : Dispositivo
    {
        readonly Modelo modelo;

        public DispositivoHid(Gestor gestor, string ruta, Modelo modelo) : base(gestor, ruta)
        {
            this.modelo = modelo;
            E.Origen = "USB";
        }

        public override string Detalle
        {
            get { return modelo.Nombre + " (USB VID_" + modelo.Vid.ToString("X4") + " PID_" + modelo.Pid.ToString("X4") + ")"; }
        }

        protected override void Atender()
        {
            int entrada, salida;
            if (!Hid.Tamanos(Ruta, out entrada, out salida) || entrada <= 0) return;
            SafeFileHandle h = Hid.Abrir(Ruta);
            SafeFileHandle h2 = Hid.Abrir(Ruta);
            if (h.IsInvalid || h2.IsInvalid) { h.Dispose(); h2.Dispose(); return; }
            using (FileStream lector = new FileStream(h, FileAccess.ReadWrite, entrada, true))
            using (FileStream escritor = new FileStream(h2, FileAccess.ReadWrite, Math.Max(1, salida), true))
            {
                byte[] buf = new byte[entrada];
                var lectura = lector.ReadAsync(buf, 0, buf.Length);
                byte[] latido = Protocolos.Latido(modelo.Protocolo);
                Stopwatch desdeLatido = Stopwatch.StartNew();
                if (latido != null) Escribir(escritor, salida, latido);
                int jugadorAvisado = 0;

                while (!salir)
                {
                    if (lectura.Wait(100))
                    {
                        if (lectura.Result <= 0) return;
                        byte[] informe = (byte[])buf.Clone();
                        lectura = lector.ReadAsync(buf, 0, buf.Length);

                        Estado prueba = new Estado();
                        int nivel = Protocolos.Leer(modelo.Protocolo, informe, prueba);
                        if (nivel == -2) { if (E.Conectado) return; continue; } // receptor sin guitarra
                        if (nivel < 0) continue;

                        if (!E.Conectado)
                        {
                            if (!gestor.Ocupar(this)) return;
                            E.Conectado = true;
                            E.Tipo = Protocolos.TipoDe(modelo.Protocolo);
                            Log(L.T(modelo.Nombre + " detectada.", modelo.Nombre + " detected.")
                                + (SeConvierte ? "" : L.T(" El juego la lee directo.", " The game reads it directly.")));
                        }
                        Protocolos.Leer(modelo.Protocolo, informe, E);
                        if (E.Tipo == Instrumento.Bateria) Golpes(); else { Inclinar(nivel); Angular(nivel * 2.0); }
                        Enviar();
                    }
                    // cada pocos segundos, para que la guitarra Live mande todos sus datos
                    if (latido != null && desdeLatido.Elapsed.TotalSeconds >= 6) { desdeLatido.Restart(); Escribir(escritor, salida, latido); }
                    // luz de jugador en los instrumentos de PlayStation 3
                    if (E.Conectado && Jugador != jugadorAvisado && (modelo.Vid == 0x12BA))
                    {
                        jugadorAvisado = Jugador;
                        Escribir(escritor, salida, new byte[] { 0x00, 0x01, 0x08, (byte)(1 << (Jugador - 1)), 0, 0, 0, 0, 0 });
                    }
                }
            }
        }

        void Golpes()
        {
            bool[] ahora = { E.Verde, E.Rojo, E.Amarillo, E.Azul, E.Naranja, E.Pedal };
            for (int i = 0; i < ahora.Length; i++) if (ahora[i]) E.Golpe(i);
        }

        // si el receptor no acepta la orden se sigue leyendo igual
        void Escribir(FileStream f, int largo, byte[] datos)
        {
            if (largo <= 0) return;
            byte[] r = new byte[largo];
            Array.Copy(datos, r, Math.Min(datos.Length, largo));
            try
            {
                if (!f.WriteAsync(r, 0, r.Length).Wait(1000)) Log(L.T("el receptor tardó en aceptar una orden.", "the receiver was slow to accept a command."));
            }
            catch (Exception ex) { if (Jugador > 0) Log(L.T("el receptor rechazó una orden: ", "the receiver rejected a command: ") + ex.GetBaseException().Message.Trim()); }
        }
    }
}
