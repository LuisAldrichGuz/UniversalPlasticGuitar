using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace UniversalPlasticGuitar
{
    // Qué controles de un instrumento ya respondieron y cuáles parecen atorados
    class Prueba
    {
        public const int Whammy = 10, Inclinar = 11, Joystick = 12;
        const double Atasco = 8; // segundos presionado sin soltar

        public Estado De;
        public Instrumento Tipo;
        readonly bool[] visto = new bool[13];
        readonly double[] desde = new double[13];

        public static int[] Controles(Instrumento tipo)
        {
            if (tipo == Instrumento.Bateria) return new int[] { 0, 1, 2, 3, 4, 5, 8, 9, 12 };
            if (tipo == Instrumento.GuitarraLive) return new int[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12 };
            return new int[] { 0, 1, 2, 3, 4, 6, 7, 8, 9, 10, 11, 12 };
        }

        public static string Nombre(Instrumento tipo, int id, string origen)
        {
            bool live = tipo == Instrumento.GuitarraLive;
            if (live && id < 6) return (id < 3 ? L.T("Negro ", "Black ") : L.T("Blanco ", "White ")) + (id % 3 + 1);
            switch (id)
            {
                case 0: return L.T("Verde", "Green");
                case 1: return L.T("Rojo", "Red");
                case 2: return L.T("Amarillo", "Yellow");
                case 3: return L.T("Azul", "Blue");
                case 4: return L.T("Naranja", "Orange");
                case 5: return L.T("Pedal", "Kick pedal");
                case 6: return L.T("Rasgueo arriba", "Strum up");
                case 7: return L.T("Rasgueo abajo", "Strum down");
                case 8: return live ? L.T("Pausa", "Pause") : "+ / Start";
                case 9: return live ? "Hero Power" : "− / Star Power";
                case Whammy: return "Whammy";
                case Inclinar: return L.T("Inclinación", "Tilt");
                default: return origen == "Wii" ? "Joystick" : L.T("Cruceta", "D-pad");
            }
        }

        static bool Activo(Estado e, int id)
        {
            bool tambor = e.Tipo == Instrumento.Bateria;
            switch (id)
            {
                case 0: return tambor ? e.Brilla(0, e.Verde) : e.Verde;
                case 1: return tambor ? e.Brilla(1, e.Rojo) : e.Rojo;
                case 2: return tambor ? e.Brilla(2, e.Amarillo) : e.Amarillo;
                case 3: return tambor ? e.Brilla(3, e.Azul) : e.Azul;
                case 4: return tambor ? e.Brilla(4, e.Naranja) : e.Naranja;
                case 5: return tambor ? e.Brilla(5, e.Pedal) : e.Pedal;
                case 6: return e.Arriba;
                case 7: return e.Abajo;
                case 8: return e.Mas;
                case 9: return e.Menos;
                case Whammy: return e.Whammy > 60;
                case Inclinar: return e.Angulo > 30 || e.Inclinacion >= 17;
                default: return Math.Abs(e.StickX - 32) > 18 || Math.Abs(e.StickY - 32) > 18;
            }
        }

        public void Reiniciar()
        {
            Array.Clear(visto, 0, visto.Length);
            Array.Clear(desde, 0, desde.Length);
        }

        // ahora: segundos
        public void Actualizar(Estado e, double ahora)
        {
            if (e != De || e.Tipo != Tipo) { Reiniciar(); De = e; Tipo = e.Tipo; }
            foreach (int id in Controles(Tipo))
            {
                if (!Activo(e, id)) { desde[id] = 0; continue; }
                visto[id] = true;
                if (desde[id] == 0) desde[id] = Math.Max(ahora, 0.001);
            }
        }

        public bool Visto(int id) { return visto[id]; }
        public bool Presionado(int id) { return desde[id] > 0; }

        // inclinar y mover el joystick se pueden sostener a propósito
        public bool Atorado(int id, double ahora)
        {
            return id < Inclinar && desde[id] > 0 && ahora - desde[id] > Atasco;
        }

        public int Respondieron()
        {
            int n = 0;
            foreach (int id in Controles(Tipo)) if (visto[id]) n++;
            return n;
        }
    }

    // Sección "Probar": cada quien ve al momento si algo no jala en su instrumento
    partial class Ventana
    {
        readonly Prueba[] pruebas = { new Prueba(), new Prueba(), new Prueba(), new Prueba() };

        void ActualizarPrueba(Estado e)
        {
            if (e == null || e.Tipo == Instrumento.Ninguno || e.Tipo == Instrumento.NoSoportado) return;
            pruebas[elegido].Actualizar(e, anim.Segundos);
        }

        // para las capturas: casi todo respondió y falta un botón
        void PruebaDeEjemplo()
        {
            Estado e = De(elegido);
            if (e == null) return;
            Prueba p = pruebas[elegido];
            p.Reiniciar();
            Estado todo = new Estado();
            todo.Tipo = e.Tipo;
            todo.Verde = todo.Rojo = todo.Amarillo = todo.Azul = todo.Arriba = todo.Abajo = todo.Mas = todo.Pedal = true;
            todo.Whammy = 90;
            todo.Angulo = 45;
            todo.StickX = 60;
            p.De = e;
            p.Tipo = e.Tipo;
            p.Actualizar(e, 1);
            Estado actual = p.De;
            p.De = todo;
            p.Actualizar(todo, 1);
            p.De = actual;
            p.Actualizar(e, 1);
        }

        void PaginaProbar(Graphics g)
        {
            for (int i = 0; i < Gestor.Maximo; i++) PestanaJugador(g, i, new RectangleF(232 + i * 198, 84, 190, 62));
            Estado e = De(elegido);
            bool hay = e != null && e.Tipo != Instrumento.Ninguno && e.Tipo != Instrumento.NoSoportado;

            if (!hay)
            {
                Tarjeta(g, new RectangleF(232, 160, 784, 580), null);
                Iconos.Dibujar(g, "Guitarra", 556, 334, 112, Color.FromArgb(70, 78, 88));
                Iconos.Dibujar(g, "Bateria", 694, 334, 100, Color.FromArgb(70, 78, 88));
                BotonIcono(g, new RectangleF(504, 438, 240, 58), "Mas", L.T("Agregar", "Add"), L.T("Agregar un instrumento", "Add an instrument"), true, false, AbrirAsistente);
                BotonIcono(g, new RectangleF(544, 652, 160, 40), "Bandera", L.T("Reportar", "Report"),
                           L.T("¿Conectaste algo y no aparece? Manda un reporte; lo revisas antes de enviarlo.", "Plugged something in and it does not show up? Send a report; you review it first."),
                           false, false, AbrirReporte);
                return;
            }

            RectangleF arriba = new RectangleF(232, 160, 784, 336);
            Tarjeta(g, arriba, null);
            GraphicsState antes = g.Save();
            using (GraphicsPath forma = Tema.Redondo(arriba, 12)) g.SetClip(forma, CombineMode.Intersect);
            Dibujo.Foco(g, arriba);
            Instrumento_(g, e, elegido, new RectangleF(250, 170, 748, 316), 624, 328, 0.82f, Etiquetas(e, !config.Xbox && elegido == 0, false));
            g.Restore(antes);

            Prueba p = pruebas[elegido];
            int[] controles = Prueba.Controles(p.Tipo);
            int listos = p.Respondieron();
            bool todo = listos == controles.Length;
            Tarjeta(g, new RectangleF(232, 508, 784, 232), null);
            Medidor(g, 252, 531, 660, listos / (float)controles.Length, todo ? Tema.Bien : Tema.Marca);
            Tema.Titulo(g, listos + "/" + controles.Length, 17, todo ? Tema.Bien : Tema.Texto, new RectangleF(916, 520, 80, 28), StringAlignment.Far);
            Ayuda(new RectangleF(252, 520, 744, 28), todo ? L.T("¡Todo responde!", "Everything works!") : L.T("Toca cada control: se prende el que responde.", "Try every control: the ones that work light up."));

            List<string> atorados = new List<string>();
            for (int k = 0; k < controles.Length; k++)
            {
                int id = controles[k];
                RectangleF r = new RectangleF(252 + (k % 7) * 107, 558 + (k / 7) * 62, 102, 54);
                bool visto = p.Visto(id), ahora = p.Presionado(id), atorado = p.Atorado(id, anim.Segundos);
                string nombre = Prueba.Nombre(p.Tipo, id, e.Origen);
                if (atorado) atorados.Add(nombre);
                float a = anim.Hacia("prueba" + id, visto ? 1 : 0, 12);
                Color color = atorado ? Tema.Aviso : Tema.Bien;
                Tema.Redonda(g, r, 10, Tema.Mezcla(Tema.Fondo, Color.FromArgb(70, color), a));
                Tema.Contorno(g, r, 10, ahora ? Color.White : visto ? color : Tema.Linea, ahora ? 2 : 1);
                Glifo(g, p.Tipo, id, e.Origen, r.X + 46, r.Y + 27);
                if (visto) Palomita(g, r.Right - 15, r.Y + 15, 9, color);
                Ayuda(r, nombre + (visto ? "" : L.T(" · aún no responde", " · no response yet")));
            }

            if (atorados.Count > 0)
            {
                Iconos.Dibujar(g, "Alerta", 264, 710, 24, Tema.Aviso);
                Tema.Escribir(g, L.T("¿Atorado? ", "Stuck? ") + string.Join(", ", atorados.ToArray()), 13, false, Tema.Aviso, new RectangleF(282, 693, 500, 34), StringAlignment.Near);
            }
            BotonIcono(g, new RectangleF(792, 692, 56, 36), "Reiniciar", null, L.T("Empezar la prueba de nuevo", "Start the test over"), false, false, delegate { p.Reiniciar(); });
            BotonIcono(g, new RectangleF(858, 692, 138, 36), "Bandera", L.T("Reportar", "Report"), L.T("Reportar mi guitarra", "Report my guitar"), true, false, AbrirReporte);
        }

        // el dibujo de cada control
        static void Glifo(Graphics g, Instrumento tipo, int id, string origen, float x, float y)
        {
            if (tipo == Instrumento.GuitarraLive && id < 6)
            {
                RectangleF r = new RectangleF(x - 14, y - 14, 28, 28);
                Tema.Redonda(g, r, 6, id < 3 ? Color.FromArgb(24, 24, 28) : Color.FromArgb(236, 236, 240));
                Tema.Contorno(g, r, 6, Color.FromArgb(150, 255, 255, 255), 1);
                Tema.Titulo(g, (id % 3 + 1).ToString(), 15, id < 3 ? Color.White : Tema.Fondo, r, StringAlignment.Center);
            }
            else if (id < 5) Traste(g, id, x, y, 14);
            else
            {
                string icono = id == 5 ? "Pedal" : id == 6 ? "Arriba" : id == 7 ? "Abajo" : id == 8 ? (tipo == Instrumento.GuitarraLive ? "Pausa" : "Mas")
                             : id == 9 ? "Estrella" : id == Prueba.Whammy ? "Whammy" : id == Prueba.Inclinar ? "Angulo" : "Mando";
                Iconos.Dibujar(g, icono, x, y, 32, id == 9 ? Tema.Cian : Color.White);
            }
        }
    }
}
