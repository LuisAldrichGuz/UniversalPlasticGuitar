using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;

namespace UniversalPlasticGuitar
{
    // Un instrumento conectado (por control de Wii, receptor USB o Xbox) y lo que se manda al juego
    abstract class Dispositivo
    {
        public readonly Estado E = new Estado();
        public readonly string Ruta;                           // identifica la conexión
        public volatile int Jugador;                           // 1..4; 0 mientras no responde
        public readonly Stopwatch Edad = Stopwatch.StartNew(); // para abandonar los que nunca responden

        protected readonly Gestor gestor;
        protected volatile bool salir;
        protected bool apagadoAdrede;
        readonly object candado = new object();
        MandoXbox xbox;
        volatile bool xboxFallo, conMando;
        bool usaTeclado;
        readonly Stopwatch turno = new Stopwatch();          // esperando a que los jugadores anteriores tengan mando
        Thread hilo;
        bool levantada;                                      // la guitarra está levantada
        readonly Stopwatch pulso = new Stopwatch();          // toque de Star Power al levantarla
        double suave, giro;

        protected Dispositivo(Gestor gestor, string ruta) { this.gestor = gestor; Ruta = ruta; }

        public virtual void Vibrar() { Log(L.T("la vibración solo está en los controles de Wii.", "rumble is only available on Wii Remotes.")); }
        public virtual void Calibrar() { Log(L.T("la calibración solo está en los controles de Wii.", "calibration is only available on Wii Remotes.")); }
        public virtual void Apagar() { Log(L.T("este instrumento no se puede apagar desde la app.", "this instrument cannot be turned off from the app.")); }
        public virtual void ActualizarLuz() { }

        // qué es exactamente, para los reportes
        public virtual string Detalle { get { return E.Tipo + " (" + E.Origen + ")"; } }

        // los instrumentos que el juego ya lee solo no se convierten, para no duplicar pulsaciones
        protected virtual bool SeConvierte { get { return gestor.Convertir; } }

        public bool PorCrearMando { get { return !conMando && !xboxFallo && SeConvierte && (gestor.SoloXbox || Jugador != 1); } }

        public bool EnviaAlJuego { get { return SeConvierte; } }

        public void Iniciar() { hilo = new Thread(Correr); hilo.IsBackground = true; hilo.Start(); }
        public void PedirSalida() { salir = true; }
        public void Esperar() { if (hilo != null) hilo.Join(1500); }

        protected void Log(string s) { gestor.Log("J" + Jugador + ": " + s); }

        protected abstract void Atender();

        protected virtual string Despedida { get { return L.T("instrumento desconectado.", "instrument disconnected."); } }

        void Correr()
        {
            try { Atender(); }
            catch (Exception ex) { if (Jugador > 0) Log(L.T("se perdió la conexión: ", "connection lost: ") + ex.GetBaseException().Message.Trim()); }
            finally
            {
                bool estaba = E.Conectado;
                E.Conectado = false;
                E.Soltar();
                CerrarSalidas();
                if (estaba) Log(Despedida);
                gestor.Liberar(this);
            }
        }

        // inclinación de 0 a 30: se suaviza y da un solo toque de Star Power cada vez que se levanta
        protected void Inclinar(int nivel)
        {
            suave = suave * 0.88 + nivel * 0.12;
            E.Inclinacion = (int)Math.Round(suave);
            bool ahora = gestor.InclinarActivo && E.Inclinacion >= gestor.Umbral - (levantada ? 3 : 0);
            if (ahora && !levantada) pulso.Restart();
            levantada = ahora;
            E.Inclinada = pulso.IsRunning && pulso.ElapsedMilliseconds < 350;
        }

        // inclinación del mástil en grados (positivo = levantado), suavizada para que no tiemble
        protected void Angular(double grados)
        {
            giro = giro * 0.85 + Math.Max(-60, Math.Min(90, grados)) * 0.15;
            E.Angulo = (int)Math.Round(giro);
        }

        // ---------- salidas ----------
        [MethodImpl(MethodImplOptions.NoInlining)]
        static MandoXbox CrearXbox() { return new MandoXbox(); }

        protected void Enviar()
        {
            if (!SeConvierte) { CerrarSalidas(); return; }
            lock (candado)
            {
                try
                {
                    if (!gestor.SoloXbox && Jugador == 1) // Clone Hero solo deja el teclado al jugador 1
                    {
                        if (xbox != null) { xbox.Dispose(); xbox = null; conMando = false; }
                        usaTeclado = true;
                        xboxFallo = false; // si luego cambia a mando, se vuelve a intentar
                        gestor.Teclas.Aplicar(E);
                        return;
                    }
                    if (usaTeclado) { gestor.Teclas.Soltar(); usaTeclado = false; }
                    if (xbox == null && !xboxFallo)
                    {
                        // en orden de jugador, para que cada instrumento caiga siempre en el mismo mando del juego
                        if (!turno.IsRunning) turno.Start();
                        if (turno.ElapsedMilliseconds < 4000 && gestor.FaltaMandoAntes(Jugador)) return;
                        try
                        {
                            xbox = CrearXbox();
                            xbox.Activar(true);
                            conMando = true;
                            turno.Reset();
                            Log(L.T("mando virtual creado.", "virtual gamepad created."));
                        }
                        catch (Exception ex)
                        {
                            xbox = null;
                            xboxFallo = true;
                            Log(L.T("no pude crear el mando virtual (¿instalaste ViGEmBus?): ", "could not create the virtual gamepad (is ViGEmBus installed?): ") + ex.GetBaseException().Message);
                            Log(L.T("Ve a Drivers y pulsa Instalar.", "Go to Drivers and press Install."));
                        }
                    }
                    if (xbox != null) xbox.Enviar(E, gestor.MandoEstandar);
                }
                catch (Exception ex) { Log(L.T("error al enviar: ", "error while sending: ") + ex.Message); }
            }
        }

        void CerrarSalidas()
        {
            lock (candado)
            {
                if (usaTeclado) { gestor.Teclas.Soltar(); usaTeclado = false; }
                if (xbox != null) { xbox.Dispose(); xbox = null; conMando = false; }
            }
        }
    }
}
