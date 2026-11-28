using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace WiiGuitarLAGG
{
    // Reparte hasta 4 controles de Wii entre los 4 jugadores de Clone Hero
    class Gestor
    {
        public const int Maximo = 4;

        public readonly Teclado Teclas;
        public readonly Action<string> Log;
        public volatile bool InclinarActivo;
        public volatile bool SoloXbox;          // falso: el jugador 1 usa teclado y los demás mando virtual
        public volatile bool MandoEstandar;     // acomodo del mando virtual
        public volatile int Umbral = 17;
        public volatile int MinutosSinUso = 5;  // 0 = no apagar solo
        public volatile bool Pausado;           // mientras se enlaza no se abren controles nuevos

        readonly object candado = new object();
        readonly Dispositivo[] puestos = new Dispositivo[Maximo];
        readonly Dictionary<string, Dispositivo> abiertos = new Dictionary<string, Dispositivo>();
        volatile bool salir;
        Thread hilo;

        public Gestor(Teclado teclado, Action<string> log) { Teclas = teclado; Log = log; }

        public Dispositivo En(int jugador) { lock (candado) return puestos[jugador - 1]; }

        public int Conectados { get { lock (candado) return puestos.Count(d => d != null); } }

        public void Iniciar() { hilo = new Thread(Buscar); hilo.IsBackground = true; hilo.Start(); }

        void Buscar()
        {
            while (!salir)
            {
                try
                {
                    // un intento que se quedó trabado no debe impedir los siguientes
                    lock (candado)
                        foreach (Dispositivo d in abiertos.Values.Where(x => !x.E.Conectado && x.Edad.Elapsed.TotalSeconds > 8).ToArray())
                        {
                            d.PedirSalida();
                            abiertos.Remove(d.Ruta);
                        }
                    foreach (string ruta in Hid.Wiimotes())
                    {
                        if (Pausado) break;
                        lock (candado)
                        {
                            if (salir || abiertos.ContainsKey(ruta) || abiertos.Count >= Maximo) continue;
                            Dispositivo d = new Dispositivo(this, ruta);
                            abiertos[ruta] = d;
                            d.Iniciar();
                        }
                    }
                }
                catch (Exception ex) { Log("Error al buscar controles: " + ex.Message); }
                Thread.Sleep(700);
            }
        }

        // el control ya respondió: se le da el primer puesto libre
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
            lock (candado) lista = puestos.Where(d => d != null).ToArray();
            if (lista.Length == 0) { Log("No hay ningún control conectado."); return; }
            foreach (Dispositivo d in lista) d.Apagar();
        }

        public void Detener()
        {
            bool habia = Conectados > 0;
            salir = true;
            Dispositivo[] lista;
            lock (candado) lista = abiertos.Values.ToArray();
            foreach (Dispositivo d in lista) d.PedirSalida();
            foreach (Dispositivo d in lista) d.Esperar();
            Teclas.Soltar();
            if (habia && MinutosSinUso > 0) Bluetooth.Apagar(0); // ahorro de pila al salir
        }
    }
}
