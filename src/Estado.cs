using System;

namespace UniversalPlasticGuitar
{
    enum Instrumento { Ninguno, Guitarra, Bateria, NoSoportado, GuitarraLive }

    // Un golpe de batería dura un instante: se sostiene lo mínimo para que el juego lo alcance a ver
    // y, si llega otro encima, se suelta un momento para que cuente aparte
    class Toque
    {
        public const int Minimo = 35; // ms
        bool antes, salida, pendiente;
        int inicio;

        public bool Leer(bool golpeado, int ahora)
        {
            bool nuevo = golpeado && !antes;
            antes = golpeado;
            if (pendiente || nuevo && !salida) { pendiente = false; inicio = ahora; return salida = true; }
            if (nuevo) { pendiente = true; return salida = false; }
            return salida = salida && (golpeado || unchecked((uint)(ahora - inicio)) < Minimo);
        }
    }

    // Estado de un instrumento, compartido entre el hilo que lo lee y la ventana.
    // En la guitarra de 6 trastes (Live): Verde, Rojo y Amarillo son los negros 1, 2 y 3;
    // Azul, Naranja y Pedal son los blancos 1, 2 y 3.
    class Estado
    {
        public volatile bool Conectado;
        public volatile Instrumento Tipo = Instrumento.Ninguno;
        public volatile int Bateria = -1; // pila del control de Wii, en %
        public volatile string Origen = "Wii"; // Wii, USB o Xbox
        public volatile bool Verde, Rojo, Amarillo, Azul, Naranja, Pedal, Arriba, Abajo, Mas, Menos, Inclinada;
        public volatile int StickX = 32, StickY = 32; // 0..63, centro 32
        public volatile int Whammy;                   // 0..100
        public volatile int Inclinacion;              // 0..30 aprox.
        public volatile int Angulo;                   // grados que está levantado el mástil, para dibujarlo
        readonly int[] golpes = new int[6];           // momento del último golpe de batería

        // Marca un golpe para que se alcance a ver en pantalla
        public void Golpe(int i) { golpes[i] = Environment.TickCount | 1; }

        public bool Brilla(int i, bool presionado)
        {
            return presionado || (golpes[i] != 0 && unchecked((uint)(Environment.TickCount - golpes[i])) < 130);
        }

        // la batería no tiene rasgueo: su joystick hace de arriba y abajo para moverse por los menús
        public bool Sube { get { return Arriba || Tipo == Instrumento.Bateria && StickY > 48; } }
        public bool Baja { get { return Abajo || Tipo == Instrumento.Bateria && StickY < 16; } }
        public bool Izquierda { get { return StickX < (Tipo == Instrumento.Bateria ? 16 : 10); } }
        public bool Derecha { get { return StickX > (Tipo == Instrumento.Bateria ? 48 : 54); } }

        public void Soltar()
        {
            Verde = Rojo = Amarillo = Azul = Naranja = Pedal = Arriba = Abajo = Mas = Menos = Inclinada = false;
            StickX = StickY = 32;
            Whammy = 0;
            Inclinacion = 0;
            Angulo = 0;
        }
    }
}
