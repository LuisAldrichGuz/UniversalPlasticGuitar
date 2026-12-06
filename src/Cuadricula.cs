using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace UniversalPlasticGuitar
{
    // Inicio: los cuatro jugadores a la vez. Cada hueco libre sirve para agregar ahí un instrumento
    partial class Ventana
    {
        bool ampliado; // viendo en grande al jugador elegido
        static readonly string[] SinEtiquetas = { "", "", "", "", "", "" };

        void Ampliar(int jugador)
        {
            elegido = jugador;
            ampliado = true;
            vistaAntes = -1;
            anim.Disparar("pagina");
        }

        void Cuatro(Graphics g)
        {
            for (int i = 0; i < Gestor.Maximo; i++)
            {
                RectangleF r = new RectangleF(232 + (i % 2) * 398, 84 + (i / 2) * 334, 386, 322);
                if (De(i) == null) Hueco(g, i, r); else Casilla(g, i, r);
            }
        }

        // puesto libre: todo el hueco es el botón de agregar
        void Hueco(Graphics g, int i, RectangleF r)
        {
            float h = Sobre(r);
            Tema.Redonda(g, r, 14, Tema.Mezcla(Color.FromArgb(18, 20, 22), Tema.Panel, h));
            using (GraphicsPath forma = Tema.Redondo(r, 14))
            using (Pen p = new Pen(Tema.Mezcla(Tema.Linea, Tema.Marca, h), 1.6f))
            {
                p.DashPattern = new float[] { 5, 4 };
                g.DrawPath(p, forma);
            }
            Ficha(g, new RectangleF(r.X + 14, r.Y + 14, 34, 34), i, Tema.Control, Tema.Tenue);
            float cx = r.X + r.Width / 2, cy = r.Y + 136;
            Tema.Circulo(g, cx, cy, 46 + 4 * h, Tema.Mezcla(Tema.Control, Tema.Marca, h));
            Iconos.Dibujar(g, "Mas", cx, cy, 64, Color.White);
            Color c = Tema.Mezcla(Tema.Tenue, Color.White, h);
            Iconos.Dibujar(g, "Guitarra", cx - 30, r.Y + 236, 38, c);
            Iconos.Dibujar(g, "Bateria", cx + 30, r.Y + 236, 34, c);
            Destello(g, r, 14);
            Ayuda(new RectangleF(cx - 66, r.Y + 214, 132, 44), L.T("Agregar guitarra o batería · jugador ", "Add a guitar or drums · player ") + (i + 1));
            int n = i;
            Agregar(r, delegate { AgregarEn(n); });
        }

        // puesto ocupado: el instrumento en vivo
        void Casilla(Graphics g, int i, RectangleF r)
        {
            Estado e = De(i);
            float h = Sobre(r);
            Tema.Redonda(g, r, 14, Tema.Panel);
            bool estrella = e.Menos || e.Inclinada;
            Tema.Contorno(g, r, 14, estrella ? Tema.Cian : Tema.Mezcla(Tema.Linea, Tema.Marca, h), estrella ? 2 : 1 + h);
            bool tiene = e.Tipo == Instrumento.Guitarra || e.Tipo == Instrumento.GuitarraLive || e.Tipo == Instrumento.Bateria;

            GraphicsState antes = g.Save();
            using (GraphicsPath forma = Tema.Redondo(r, 14)) g.SetClip(forma, CombineMode.Intersect);
            RectangleF escena = new RectangleF(r.X + 16, r.Y + 60, r.Width - 32, 206);
            Dibujo.Foco(g, escena);
            if (tiene) Instrumento_(g, e, i, escena, escena.X + escena.Width / 2, escena.Y + escena.Height / 2, 0.46f, SinEtiquetas);
            else
            {
                float cx = escena.X + escena.Width / 2, cy = escena.Y + escena.Height / 2;
                Iconos.Dibujar(g, "Enchufe", cx - 66, cy, 48, Tema.Aviso);
                Iconos.Dibujar(g, "Guitarra", cx + 4, cy, 48, Tema.Gris);
                Iconos.Dibujar(g, "Bateria", cx + 66, cy, 42, Tema.Gris);
            }
            g.Restore(antes);

            float conecta = anim.Pulso("conecta" + i, 0.7f);
            if (conecta >= 0) Tema.Redonda(g, r, 14, Color.FromArgb((int)(120 * (1 - conecta)), Tema.Marca));

            Ficha(g, new RectangleF(r.X + 14, r.Y + 14, 34, 34), i, Tema.Marca, Color.White);
            if (tiene) Iconos.Dibujar(g, IconoDe(e), r.X + 74, r.Y + 31, 30, Tema.Texto);
            Pila(g, r.X + (tiene ? 98 : 62), r.Y + 27, e.Bateria, e.Origen);
            if (estrella)
            {
                RectangleF s = new RectangleF(r.Right - 60, r.Y + 15, 46, 32);
                Tema.Redonda(g, s, 16, Tema.Cian);
                Iconos.Dibujar(g, "Estrella", s.X + 23, s.Y + 16, 22, Tema.Fondo);
            }

            int n = i;
            Agregar(r, delegate { Ampliar(n); }); // los botones van encima y tienen prioridad
            if (!tiene) Ayuda(escena, L.T("Conecta la guitarra o la batería al control", "Plug a guitar or drums into the remote"));
            Ayuda(new RectangleF(r.X + 52, r.Y + 14, 150, 34), Nombre(e) + " · " + e.Origen);
            BotonIcono(g, new RectangleF(r.X + 14, r.Y + 272, 60, 38), "Probar", null, L.T("Probar los botones", "Test the buttons"), false, false,
                       delegate { elegido = n; IrA(Probar); });
            if (e.Origen == "Wii")
                BotonIcono(g, new RectangleF(r.X + 82, r.Y + 272, 60, 38), "Apagar", null, L.T("Apagar este control", "Turn this remote off"), false, false,
                           delegate { ConJugador(n, d => d.Apagar()); });
            BotonIcono(g, new RectangleF(r.Right - 74, r.Y + 272, 60, 38), "Ampliar", null, L.T("Ver en grande", "Full view"), true, false, delegate { Ampliar(n); });
        }
    }
}
