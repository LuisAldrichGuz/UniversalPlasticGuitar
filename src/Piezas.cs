using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace WiiGuitarLAGG
{
    // Controles de la interfaz (los botones no se mueven: reaccionan con color y brillo)
    partial class Ventana
    {
        RectangleF Deslizador = new RectangleF(548, 232, 448, 38);

        void Agregar(RectangleF r, Action accion)
        {
            Zona z = new Zona();
            z.R = r;
            z.Accion = accion;
            zonas.Add(z);
        }

        bool Encima(RectangleF r) { return r.Contains(raton); }

        // destello blanco que se apaga tras un clic
        void Destello(Graphics g, RectangleF r)
        {
            float p = anim.Pulso("clic" + Clave(r), 0.35f);
            if (p >= 0) Tema.Forma(g, Tema.Para(r, 7), Color.FromArgb((int)(150 * (1 - p)), 255, 255, 255), 0);
        }

        // franja delgada en el borde inferior de un control
        static void Base(Graphics g, RectangleF r, Color c, float alto)
        {
            float sesgo = 7 * alto / r.Height;
            using (SolidBrush b = new SolidBrush(c))
                g.FillPolygon(b, new PointF[]
                {
                    new PointF(r.X + 7 - sesgo, r.Bottom - alto), new PointF(r.Right - sesgo, r.Bottom - alto),
                    new PointF(r.Right, r.Bottom), new PointF(r.X + 7, r.Bottom)
                });
        }

        void Boton(Graphics g, RectangleF r, string texto, float letra, bool principal, bool ocupado, Action accion)
        {
            float h = anim.Hacia("sobre" + Clave(r), Encima(r) ? 1 : 0, 16);
            Color fondo = principal ? Tema.Mezcla(Tema.Marca, Tema.RojoOscuro, h) : Tema.Mezcla(Tema.Control, Tema.Marca, h);
            Tema.Forma(g, Tema.Para(r, 7), fondo, 4);
            if (ocupado) // franjas que corren mientras se busca el control
            {
                anim.Mantener();
                GraphicsState antes = g.Save();
                using (GraphicsPath forma = Tema.Para(r, 7)) g.SetClip(forma, CombineMode.Intersect);
                float corre = anim.Segundos * 45 % 28;
                using (SolidBrush b = new SolidBrush(Color.FromArgb(120, Tema.RojoOscuro)))
                    for (float x = r.X - 84 + corre; x < r.Right; x += 28)
                        g.FillPolygon(b, new PointF[] { new PointF(x, r.Bottom), new PointF(x + 30, r.Y), new PointF(x + 44, r.Y), new PointF(x + 14, r.Bottom) });
                g.Restore(antes);
            }
            using (Pen p = new Pen(Color.FromArgb(55, 255, 255, 255), 1.5f))
                g.DrawLine(p, r.X + 1, r.Y + 0.75f, r.Right - 8, r.Y + 0.75f);
            Base(g, r, principal ? Tema.RojoOscuro : Tema.Mezcla(Tema.Marca, Tema.RojoOscuro, h), 4);
            Destello(g, r);
            Tema.Titulo(g, texto, letra, Color.White, new RectangleF(r.X, r.Y - 1, r.Width, r.Height), StringAlignment.Center, 2);
            Agregar(r, accion);
        }

        // opciones excluyentes: la elegida es una ficha blanca que se desliza, como el menú del portafolio
        void Segmentos(Graphics g, RectangleF r, string[] textos, float letra, int activo, Action<int> elegir)
        {
            Tema.Forma(g, Tema.Para(RectangleF.Inflate(r, 3, 3), 9), Tema.Fondo, 0);
            float w = r.Width / textos.Length;
            float pos = anim.Hacia("ficha" + Clave(r), activo, 18);
            for (int i = 0; i < textos.Length; i++)
            {
                RectangleF s = new RectangleF(r.X + i * w, r.Y, w - 2, r.Height);
                float h = anim.Hacia("sobre" + Clave(s), Encima(s) ? 1 : 0, 16);
                Tema.Forma(g, Tema.Para(s, 7), Tema.Mezcla(Tema.Control, Tema.RojoOscuro, h), 0);
            }
            RectangleF ficha = new RectangleF(r.X + pos * w, r.Y, w - 2, r.Height);
            Tema.Forma(g, Tema.Para(ficha, 7), Color.White, 0);
            Base(g, ficha, Tema.Marca, 5);
            for (int i = 0; i < textos.Length; i++)
            {
                int n = i;
                RectangleF s = new RectangleF(r.X + i * w, r.Y, w - 2, r.Height);
                float tapado = Math.Max(0, 1 - Math.Abs(pos - i));
                Destello(g, s);
                Tema.Titulo(g, textos[i], letra, Tema.Mezcla(Tema.Gris, Tema.Fondo, tapado),
                            new RectangleF(s.X, s.Y - 2 * tapado, s.Width, s.Height), StringAlignment.Center, 0);
                Agregar(s, delegate { elegir(n); });
            }
        }

        void Interruptor(Graphics g, float x, float y, float ancho, string texto, bool activo, Action accion)
        {
            RectangleF zona = new RectangleF(x, y, ancho, 30);
            float t = anim.Hacia("llave" + Clave(zona), activo ? 1 : 0, 16);
            Tema.Forma(g, Tema.Para(new RectangleF(x, y, 70, 30), 8), Tema.Mezcla(Tema.Control, Tema.Marca, t), 3);
            RectangleF perilla = new RectangleF(x + 4 + 34 * t, y + 4, 28, 22);
            Tema.Forma(g, Tema.Para(perilla, 6), Tema.Mezcla(Tema.Tenue, Color.White, t), 0);
            Tema.Titulo(g, t > 0.5f ? "Sí" : "No", 13, Color.White,
                        new RectangleF(t > 0.5f ? x + 6 : x + 35, y, 30, 29), StringAlignment.Center, 0);
            Tema.Escribir(g, texto, 15, false, Encima(zona) ? Color.White : Tema.Gris, new RectangleF(x + 84, y, ancho - 84, 30), StringAlignment.Near);
            Agregar(zona, accion);
        }

        // ángulo de Star Power: casillas que se llenan al levantar la guitarra y una marca que se arrastra
        void BarraAngulo(Graphics g, int inclinacion)
        {
            float paso = Deslizador.Width / 20;
            float nivel = anim.Hacia("angulo", inclinacion, 20);
            for (int k = 0; k < 20; k++)
            {
                int valor = 9 + k;
                bool zona = valor > config.Umbral;
                float lleno = Math.Max(0, Math.Min(1, nivel - valor + 1));
                Color c = Tema.Mezcla(zona ? Color.FromArgb(30, 72, 86) : Tema.Control, zona ? Tema.Cian : Tema.Marca, lleno);
                Tema.Forma(g, Tema.Para(new RectangleF(Deslizador.X + k * paso, Deslizador.Y + 12, paso + 3, 26), 6), c, 0);
            }
            float x = Deslizador.X + (anim.Hacia("umbral", config.Umbral, 24) - 8) * paso + 3;
            using (GraphicsPath marca = new GraphicsPath())
            {
                marca.AddPolygon(new PointF[]
                {
                    new PointF(x - 11, Deslizador.Y - 2), new PointF(x + 11, Deslizador.Y - 2), new PointF(x + 11, Deslizador.Y + 8),
                    new PointF(x + 4, Deslizador.Y + 15), new PointF(x + 7, Deslizador.Y + 42), new PointF(x - 1, Deslizador.Y + 42),
                    new PointF(x - 4, Deslizador.Y + 15), new PointF(x - 11, Deslizador.Y + 8)
                });
                Tema.Rellenar(g, marca, Color.White, 3);
            }
        }

        static void Tarjeta(Graphics g, RectangleF r, string titulo)
        {
            Tema.Forma(g, Tema.Cortada(r, 15), Tema.Panel, 5);
            if (titulo == null) return;
            Tema.Forma(g, Tema.Para(new RectangleF(r.X + 20, r.Y + 17, 12, 16), 4), Tema.Marca, 0);
            Tema.Titulo(g, titulo, 16, Color.White, new RectangleF(r.X + 40, r.Y + 11, r.Width - 48, 28), StringAlignment.Near, 2);
        }

        // pestaña principal del encabezado
        void Navegacion(Graphics g, int i, string texto, RectangleF r)
        {
            float a = anim.Hacia("nav" + i, pagina == i ? 1 : 0, 14);
            float h = anim.Hacia("sobre" + Clave(r), Encima(r) ? 1 : 0, 16);
            Color fondo = Tema.Mezcla(Tema.Mezcla(Tema.Panel, Tema.RojoOscuro, h), Color.White, a);
            Tema.Forma(g, Tema.Para(r, 10), fondo, 3 + a);
            if (a > 0.05f) Base(g, r, Tema.Marca, 5 * a);
            if (i == Conexion && enlazando) // punto que late mientras busca
            {
                anim.Mantener();
                Tema.Circulo(g, r.Right - 17, r.Y + 10, 3 + 2 * (float)Math.Abs(Math.Sin(anim.Segundos * 5)), Tema.Cian);
            }
            Destello(g, r);
            Tema.Titulo(g, texto, 15, Tema.Mezcla(Tema.Gris, Tema.Fondo, a), new RectangleF(r.X, r.Y - 1, r.Width, r.Height),
                        StringAlignment.Center, 0);
            int n = i;
            Agregar(r, delegate { IrA(n); });
        }

        // botón de apagado rápido
        void BotonPower(Graphics g, RectangleF r, bool activo)
        {
            float h = anim.Hacia("sobre" + Clave(r), Encima(r) ? 1 : 0, 16);
            float t = anim.Hacia("encendido", activo ? 1 : 0, 10);
            Color fondo = Tema.Mezcla(Tema.Control, Tema.Mezcla(Tema.Marca, Tema.RojoOscuro, h), t);
            Tema.Forma(g, Tema.Para(r, 10), fondo, 4);
            Destello(g, r);
            using (Pen p = new Pen(Tema.Mezcla(Tema.Tenue, Color.White, t), 3.5f))
            {
                float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2;
                p.StartCap = p.EndCap = LineCap.Round;
                g.DrawArc(p, cx - 10, cy - 9, 20, 20, -55, 290);
                g.DrawLine(p, cx, cy - 13, cx, cy - 1);
            }
            Agregar(r, delegate { gestor.ApagarTodos(); });
        }

        static string Nombre(Estado e)
        {
            return e == null ? "Libre" : e.Tipo == Instrumento.Guitarra ? "Guitarra"
                 : e.Tipo == Instrumento.Bateria ? "Batería" : "Sin instrumento";
        }

        // pila en cinco segmentos con su porcentaje
        static void Pila(Graphics g, float x, float y, int porcentaje, bool sobreRojo, float carga)
        {
            Color c = porcentaje >= 0 && porcentaje < 25 ? Color.Orange : sobreRojo ? Color.White : Tema.Bien;
            for (int k = 0; k < 5; k++)
                Tema.Forma(g, Tema.Para(new RectangleF(x + k * 11, y, 12, 11), 3),
                           porcentaje * carga > k * 20 ? c : Color.FromArgb(70, 255, 255, 255), 0);
            Tema.Escribir(g, porcentaje >= 0 ? porcentaje + "%" : "--", 13, false, Color.White,
                          new RectangleF(x + 60, y - 5, 50, 21), StringAlignment.Near);
        }
    }
}
