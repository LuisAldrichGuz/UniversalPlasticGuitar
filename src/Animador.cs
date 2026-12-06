using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace UniversalPlasticGuitar
{
    // Animaciones sencillas: valores que se acercan a su meta y pulsos que duran un momento.
    // Se respeta el ajuste de Windows para quitar animaciones.
    class Animador
    {
        [DllImport("user32.dll")]
        static extern bool SystemParametersInfo(uint accion, uint p, ref int valor, uint avisar);

        public bool Activo;
        public bool Moviendo { get; private set; } // queda algo por animar: hay que volver a dibujar

        readonly Dictionary<string, float> valores = new Dictionary<string, float>();
        readonly Dictionary<string, double> pulsos = new Dictionary<string, double>();
        readonly Stopwatch reloj = Stopwatch.StartNew();
        double antes;
        float paso;

        public Animador(bool activar)
        {
            int sistema = 1;
            SystemParametersInfo(0x1042, 0, ref sistema, 0); // SPI_GETCLIENTAREAANIMATION
            Activo = activar && sistema != 0;
        }

        // reloj fijo para generar los GIF cuadro por cuadro; negativo = tiempo real
        public double Simulado = -1;
        double Ahora { get { return Simulado >= 0 ? Simulado : reloj.Elapsed.TotalSeconds; } }

        public float Segundos { get { return (float)Ahora; } }

        // llamar al empezar cada cuadro
        public void Cuadro()
        {
            double ahora = Ahora;
            paso = (float)Math.Min(0.05, ahora - antes);
            antes = ahora;
            Moviendo = false;
        }

        public void Mantener() { if (Activo) Moviendo = true; }

        // acerca suavemente un valor a su meta; la primera vez arranca ya en ella
        public float Hacia(string clave, float meta, float rapidez)
        {
            if (!Activo) return meta;
            float v;
            if (!valores.TryGetValue(clave, out v)) v = meta;
            v += (meta - v) * (1 - (float)Math.Exp(-rapidez * paso));
            if (Math.Abs(meta - v) < 0.004f) v = meta; else Moviendo = true;
            valores[clave] = v;
            return v;
        }

        public void Disparar(string clave)
        {
            if (!Activo) return;
            pulsos[clave] = Ahora;
            Moviendo = true;
        }

        // avance de un pulso de 0 a 1, o -1 si no está en marcha
        public float Pulso(string clave, float duracion)
        {
            double inicio;
            if (!pulsos.TryGetValue(clave, out inicio)) return -1;
            float p = (float)((Ahora - inicio) / duracion);
            if (p >= 1) { pulsos.Remove(clave); Moviendo = true; return -1; }
            Moviendo = true;
            return p;
        }

        // frena al final
        public static float Suave(float t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return 1 - (1 - t) * (1 - t) * (1 - t);
        }
    }
}
