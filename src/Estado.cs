using System;

namespace WiiGuitarLAGG
{
    enum Instrumento { Ninguno, Guitarra, Bateria, NoSoportado }

    // Estado de un instrumento, compartido entre el hilo que lo lee y la ventana
    class Estado
    {
        public volatile bool Conectado;
        public volatile Instrumento Tipo = Instrumento.Ninguno;
        public volatile int Bateria = -1; // pila del control, en %
        public volatile bool Verde, Rojo, Amarillo, Azul, Naranja, Pedal, Arriba, Abajo, Mas, Menos, Inclinada;
        public volatile int StickX = 32, StickY = 32; // 0..63, centro 32
        public volatile int Whammy;                   // 0..100
        public volatile int Inclinacion;              // 0..30 aprox.
        readonly int[] golpes = new int[6];           // momento del último golpe de batería

        // Marca un golpe para que se alcance a ver en pantalla
        public void Golpe(int i) { golpes[i] = Environment.TickCount | 1; }

        public bool Brilla(int i, bool presionado)
        {
            return presionado || (golpes[i] != 0 && unchecked((uint)(Environment.TickCount - golpes[i])) < 130);
        }

        public void Soltar()
        {
            Verde = Rojo = Amarillo = Azul = Naranja = Pedal = Arriba = Abajo = Mas = Menos = Inclinada = false;
            StickX = StickY = 32;
            Whammy = 0;
            Inclinacion = 0;
        }
    }
}
