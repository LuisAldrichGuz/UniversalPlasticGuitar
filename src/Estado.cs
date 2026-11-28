namespace WiiGuitarLAGG
{
    // Estado compartido entre el hilo que lee la guitarra y la ventana
    class Estado
    {
        public volatile bool Conectado;
        public volatile bool Guitarra;
        public volatile int Bateria = -1;
        public volatile bool Verde, Rojo, Amarillo, Azul, Naranja, Arriba, Abajo, Mas, Menos, Inclinada;
        public volatile int StickX = 32, StickY = 32; // 0..63, centro 32
        public volatile int Whammy;                   // 0..100
        public volatile int Inclinacion;              // 0..30 aprox.

        public void Soltar()
        {
            Verde = Rojo = Amarillo = Azul = Naranja = Arriba = Abajo = Mas = Menos = Inclinada = false;
            StickX = StickY = 32;
            Whammy = 0;
            Inclinacion = 0;
        }
    }
}
