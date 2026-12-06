using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;

namespace UniversalPlasticGuitar
{
    // Encuentra instrumentos (control de Wii, USB y Xbox 360) y los reparte entre los 4 jugadores
    class Gestor
    {
        public const int Maximo = 4;

        public readonly Teclado Teclas;
        public readonly Action<string> Log;
        public volatile bool InclinarActivo;
        public volatile bool SoloXbox;          // falso: el jugador 1 usa teclado y los demás mando virtual
        public volatile bool MandoEstandar;     // acomodo del mando virtual
        public volatile bool Convertir;         // convertir también los instrumentos USB y Xbox
        public volatile int Umbral = 17;
        public volatile int MinutosSinUso = 5;  // 0 = no apagar solo
        public volatile bool Pausado;           // mientras se enlaza no se abren controles nuevos

        readonly object candado = new object();
        readonly Dispositivo[] puestos = new Dispositivo[Maximo];
        readonly Dictionary<string, Dispositivo> abiertos = new Dictionary<string, Dispositivo>();
        readonly Stopwatch revisionXboxOne = new Stopwatch();
        string avisadoXboxOne;
        volatile bool salir;
        Thread hilo;

        public Gestor(Teclado teclado, Action<string> log) { Teclas = teclado; Log = log; }

        public Dispositivo En(int jugador) { lock (candado) return puestos[jugador - 1]; }

        public int Conectados { get { lock (candado) return puestos.Count(d => d != null); } }

        // controles de Wii respondiendo: es lo que cuenta al enlazar
        public int ControlesWii { get { lock (candado) return puestos.Count(d => d is DispositivoWii); } }

        public void Iniciar() { hilo = new Thread(Buscar); hilo.IsBackground = true; hilo.Start(); }

        void Registrar(string ruta, Func<Dispositivo> crear)
        {
            lock (candado)
            {
                if (salir || abiertos.ContainsKey(ruta) || abiertos.Count >= 12) return;
                Dispositivo d = crear();
                abiertos[ruta] = d;
                d.Iniciar();
            }
        }

        void Buscar()
        {
            while (!salir)
            {
                try
                {
                    // un intento de control de Wii que se quedó trabado no debe impedir los siguientes
                    lock (candado)
                        foreach (Dispositivo d in abiertos.Values.Where(x => x is DispositivoWii && !x.E.Conectado && x.Edad.Elapsed.TotalSeconds > 8).ToArray())
                        {
                            d.PedirSalida();
                            abiertos.Remove(d.Ruta);
                        }
                    if (!Pausado) BuscarUnaVez();
                }
                catch (Exception ex) { Log(L.T("Error al buscar instrumentos: ", "Error while looking for instruments: ") + ex.Message); }
                Thread.Sleep(700);
            }
        }

        void BuscarUnaVez()
        {
            foreach (string encontrada in Hid.Rutas())
            {
                string ruta = encontrada;
                int vid, pid;
                if (!Hid.VidPid(ruta, out vid, out pid)) continue;
                if (Hid.EsWiimote(vid, pid)) { Registrar(ruta, () => new DispositivoWii(this, ruta)); continue; }
                Modelo m = Protocolos.Buscar(vid, pid);
                if (m == null || (m.Revision != 0 && Hid.Revision(ruta) != m.Revision)) continue;
                Registrar(ruta, () => new DispositivoHid(this, ruta, m));
            }
            for (int i = 0; i < 4; i++)
            {
                Protocolo? p = DispositivoXInput.Identificar(i);
                if (p == null) continue;
                int puesto = i;
                string ruta = "xinput:" + i;
                Registrar(ruta, () => new DispositivoXInput(this, ruta, puesto, p.Value));
            }
            if (!revisionXboxOne.IsRunning || revisionXboxOne.Elapsed.TotalSeconds > 5)
            {
                revisionXboxOne.Restart();
                string one = Hid.UsbPresente(Protocolos.XboxOne);
                if (one != null && one != avisadoXboxOne)
                {
                    Log(L.T("Detecté un instrumento de Xbox One. Windows no deja leerlo directo: usa RB4InstrumentMapper (viene incluido, en Drivers).",
                            "Found an Xbox One instrument. Windows cannot read it directly: use RB4InstrumentMapper (included, in Drivers)."));
                }
                avisadoXboxOne = one;
            }
        }

        // el instrumento ya respondió: se le da el primer puesto libre
        public bool Ocupar(Dispositivo d)
        {
            lock (candado)
            {
                Dispositivo vigente; // un intento ya abandonado no puede ocupar un puesto
                if (!abiertos.TryGetValue(d.Ruta, out vigente) || vigente != d) return false;
                for (int i = 0; i < Maximo; i++)
                    if (puestos[i] == null) { puestos[i] = d; d.Jugador = i + 1; return true; }
                return false;
            }
        }

        public void Liberar(Dispositivo d)
        {
            lock (candado)
            {
                if (d.Jugador > 0 && puestos[d.Jugador - 1] == d) puestos[d.Jugador - 1] = null;
                Dispositivo vigente;
                if (abiertos.TryGetValue(d.Ruta, out vigente) && vigente == d) abiertos.Remove(d.Ruta);
            }
        }

        public bool FaltaMandoAntes(int jugador)
        {
            lock (candado) return puestos.Any(d => d != null && d.Jugador < jugador && d.PorCrearMando);
        }

        // cambia de jugador; si el puesto está ocupado, se intercambian
        public void Mover(Dispositivo d, int jugador)
        {
            lock (candado)
            {
                int actual = d.Jugador;
                if (actual == jugador || actual < 1 || puestos[actual - 1] != d) return;
                Dispositivo otro = puestos[jugador - 1];
                puestos[jugador - 1] = d;
                puestos[actual - 1] = otro;
                d.Jugador = jugador;
                d.ActualizarLuz();
                if (otro != null) { otro.Jugador = actual; otro.ActualizarLuz(); }
            }
        }

        public void ApagarTodos()
        {
            Dispositivo[] lista;
            lock (candado) lista = puestos.Where(d => d is DispositivoWii).ToArray();
            if (lista.Length == 0) { Log(L.T("No hay ningún control de Wii conectado.", "No Wii Remote is connected.")); return; }
            foreach (Dispositivo d in lista) d.Apagar();
        }

        public void Detener()
        {
            bool habiaWii = ControlesWii > 0;
            salir = true;
            Dispositivo[] lista;
            lock (candado) lista = abiertos.Values.ToArray();
            foreach (Dispositivo d in lista) d.PedirSalida();
            foreach (Dispositivo d in lista) d.Esperar();
            Teclas.Soltar();
            if (habiaWii && MinutosSinUso > 0) Bluetooth.Apagar(0); // ahorro de pila al salir
        }
    }
}
