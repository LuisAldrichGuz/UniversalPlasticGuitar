using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace UniversalPlasticGuitar
{
    // Controles de la interfaz
    partial class Ventana
    {
        RectangleF Deslizador = new RectangleF(652, 226, 340, 28);

        string ayudaTexto;      // explicacion de lo que esta bajo el raton
        RectangleF ayudaDe;
        readonly List<RectangleF> conAyuda = new List<RectangleF>();

        // con iconos en vez de texto, la explicacion sale al pasar el raton
        void Ayuda(RectangleF r, string texto)
        {
            conAyuda.Add(r);
            if (Encima(r)) { ayudaTexto = texto; ayudaDe = r; }
        }

        void PintarAyuda(Graphics g)
        {
            if (ayudaTexto == null) return;
            using (Font f = new Font("Segoe UI", 13, FontStyle.Regular, GraphicsUnit.Pixel))
            {
                SizeF t = g.MeasureString(ayudaTexto, f, 320);
                float w = t.Width + 22, h = t.Height + 12;
                float x = Math.Max(6, Math.Min(Ancho - w - 6, ayudaDe.X + ayudaDe.Width / 2 - w / 2));
                float y = ayudaDe.Bottom + 8;
                if (y + h > Alto - 6) y = ayudaDe.Y - h - 8;
                if (y < 6) y = Alto - h - 6;
                RectangleF r = new RectangleF(x, y, w, h);
                Tema.Redonda(g, new RectangleF(r.X, r.Y + 3, r.Width, r.Height), 8, Color.FromArgb(110, 0, 0, 0));
                Tema.Redonda(g, r, 8, Color.FromArgb(244, 246, 248));
                using (SolidBrush b = new SolidBrush(Tema.Fondo)) g.DrawString(ayudaTexto, f, b, new RectangleF(x + 11, y + 6, t.Width + 2, t.Height + 2));
            }
        }

        // boton con icono (y una palabra, si hace falta)
        void BotonIcono(Graphics g, RectangleF r, string icono, string texto, string ayuda, bool principal, bool ocupado, Action accion)
        {
            Boton(g, r, "", 13, principal, ocupado, accion);
            float tam = Math.Min(26, r.Height * 0.58f);
            if (texto == null) Iconos.Dibujar(g, icono, r.X + r.Width / 2, r.Y + r.Height / 2, tam, Color.White);
            else IconoTexto(g, r, icono, texto, r.Height >= 60 ? 19 : r.Height >= 46 ? 16 : 14, tam, Color.White);
            if (ayuda != null) Ayuda(r, ayuda);
        }

        // icono y palabra, centrados juntos
        static void IconoTexto(Graphics g, RectangleF r, string icono, string texto, float letra, float tam, Color c)
        {
            float w;
            using (Font f = new Font("Segoe UI Semibold", letra, FontStyle.Regular, GraphicsUnit.Pixel))
                w = g.MeasureString(texto, f, 1000, StringFormat.GenericTypographic).Width + 3;
            w = Math.Min(w, r.Width - tam - 14);
            float x = r.X + (r.Width - tam - 7 - w) / 2;
            Iconos.Dibujar(g, icono, x + tam / 2, r.Y + r.Height / 2, tam, c);
            Tema.Titulo(g, texto, letra, c, new RectangleF(x + tam + 4, r.Y, w + 12, r.Height), StringAlignment.Near);
        }

        // tarjeta con icono y titulo corto
        static void Cabecera(Graphics g, RectangleF r, string icono, string titulo)
        {
            Tarjeta(g, r, null);
            Iconos.Dibujar(g, icono, r.X + 30, r.Y + 26, 22, Tema.RojoClaro);
            Tema.Titulo(g, titulo, 16, Tema.Texto, new RectangleF(r.X + 48, r.Y + 14, r.Width - 60, 24), StringAlignment.Near);
        }

        static string IconoDe(Estado e) { return e != null && e.Tipo == Instrumento.Bateria ? "Bateria" : "Guitarra"; }

        static string IconoOrigen(string origen)
        {
            return origen == "Wii" ? "Bluetooth" : origen == "USB" ? "Usb" : origen == "Xbox" ? "MandoXbox" : "Receptor";
        }

        // ficha con el numero de jugador
        static void Ficha(Graphics g, RectangleF r, int jugador, Color fondo, Color numero)
        {
            Tema.Redonda(g, r, 8, fondo);
            Tema.Titulo(g, (jugador + 1).ToString(), r.Height * 0.47f, numero, r, StringAlignment.Center);
        }

        // el color de un traste, o el icono de cualquier otro control
        static void Traste(Graphics g, int i, float x, float y, float radio)
        {
            Tema.Circulo(g, x, y + 2, radio, Color.FromArgb(120, 0, 0, 0));
            Tema.Circulo(g, x, y, radio, Tema.Trastes[i]);
            Tema.Circulo(g, x, y, radio * 0.55f, Color.FromArgb(70, 0, 0, 0));
        }

        void Agregar(RectangleF r, Action accion)
        {
            Zona z = new Zona();
            z.R = r;
            z.Accion = accion;
            zonas.Add(z);
        }

        bool Encima(RectangleF r) { return r.Contains(raton); }

        float Sobre(RectangleF r) { return anim.Hacia("sobre" + Clave(r), Encima(r) ? 1 : 0, 16); }

        // brillo suave tras un clic
        void Destello(Graphics g, RectangleF r, float radio)
        {
            float p = anim.Pulso("clic" + Clave(r), 0.35f);
            if (p >= 0) Tema.Redonda(g, r, radio, Color.FromArgb((int)(70 * (1 - p)), 255, 255, 255));
        }

        void Boton(Graphics g, RectangleF r, string texto, float letra, bool principal, bool ocupado, Action accion)
        {
            float h = Sobre(r);
            if (principal) Tema.Redonda(g, r, 8, Tema.Mezcla(Tema.Marca, Color.FromArgb(226, 36, 66), h));
            else
            {
                Tema.Redonda(g, r, 8, Tema.Mezcla(Tema.Control, Color.FromArgb(48, 55, 62), h));
                Tema.Contorno(g, r, 8, Tema.Mezcla(Tema.Linea, Color.FromArgb(92, 100, 110), h), 1);
            }
            if (ocupado) // barra que avanza mientras trabaja
            {
                anim.Mantener();
                GraphicsState antes = g.Save();
                using (GraphicsPath forma = Tema.Redondo(r, 8)) g.SetClip(forma, CombineMode.Intersect);
                float p = anim.Segundos * 0.7f % 1.4f - 0.4f;
                using (SolidBrush b = new SolidBrush(Color.FromArgb(170, 255, 255, 255)))
                    g.FillRectangle(b, r.X + r.Width * p, r.Bottom - 3, r.Width * 0.4f, 3);
                g.Restore(antes);
            }
            Destello(g, r, 8);
            Tema.Titulo(g, texto, letra, Color.White, r, StringAlignment.Center);
            Agregar(r, accion);
        }

        // opciones excluyentes: la elegida se desliza
        void Segmentos(Graphics g, RectangleF r, string[] textos, float letra, int activo, Action<int> elegir, string[] iconos = null)
        {
            RectangleF caja = RectangleF.Inflate(r, 3, 3);
            Tema.Redonda(g, caja, 10, Tema.Fondo);
            Tema.Contorno(g, caja, 10, Tema.Linea, 1);
            float w = r.Width / textos.Length;
            float pos = anim.Hacia("ficha" + Clave(r), activo, 18);
            for (int i = 0; i < textos.Length; i++)
            {
                RectangleF s = new RectangleF(r.X + i * w, r.Y, w, r.Height);
                float h = Sobre(s);
                if (h > 0.01f) Tema.Redonda(g, s, 8, Color.FromArgb((int)(20 * h), 255, 255, 255));
            }
            Tema.Redonda(g, new RectangleF(r.X + pos * w, r.Y, w, r.Height), 8, Tema.Marca);
            for (int i = 0; i < textos.Length; i++)
            {
                int n = i;
                RectangleF s = new RectangleF(r.X + i * w, r.Y, w, r.Height);
                Color c = Tema.Mezcla(Tema.Tenue, Color.White, 1 - Math.Abs(pos - i));
                if (iconos == null) Tema.Titulo(g, textos[i], letra, c, s, StringAlignment.Center);
                else IconoTexto(g, s, iconos[i], textos[i], letra, 20, c);
                Agregar(s, delegate { elegir(n); });
            }
        }

        void Interruptor(Graphics g, float x, float y, float ancho, string icono, string texto, bool activo, Action accion)
        {
            RectangleF zona = new RectangleF(x, y, ancho, 26);
            float t = anim.Hacia("llave" + Clave(zona), activo ? 1 : 0, 16);
            RectangleF via = new RectangleF(x + ancho - 46, y + 2, 44, 22);
            Tema.Redonda(g, via, 11, Tema.Mezcla(Color.FromArgb(52, 59, 66), Tema.Marca, t));
            Tema.Circulo(g, via.X + 11 + 22 * t, via.Y + 11, 8, Color.White);
            Color c = Encima(zona) ? Color.White : Tema.Gris;
            Iconos.Dibujar(g, icono, x + 11, y + 13, 21, c);
            Tema.Escribir(g, texto, 14, false, c, new RectangleF(x + 28, y, ancho - 84, 26), StringAlignment.Near);
            Agregar(zona, accion);
        }

        // ángulo de Star Power: barra con el nivel en vivo y un punto que se arrastra
        void BarraAngulo(Graphics g, int inclinacion)
        {
            float paso = Deslizador.Width / 20;
            float y = Deslizador.Y + Deslizador.Height / 2;
            float marca = Deslizador.X + (anim.Hacia("umbral", config.Umbral, 24) - 8) * paso;
            Tema.Redonda(g, new RectangleF(Deslizador.X, y - 3, Deslizador.Width, 6), 3, Tema.Control);
            Tema.Redonda(g, new RectangleF(marca, y - 3, Deslizador.Right - marca, 6), 3, Color.FromArgb(60, Tema.Cian));
            float nivel = Math.Max(0, Math.Min(20, anim.Hacia("angulo", inclinacion, 20) - 8)) * paso;
            if (nivel > 1)
                Tema.Redonda(g, new RectangleF(Deslizador.X, y - 3, nivel, 6), 3, Deslizador.X + nivel >= marca ? Tema.Cian : Tema.Marca);
            Tema.Circulo(g, marca, y + 1.5f, 11, Color.FromArgb(70, 0, 0, 0));
            Tema.Circulo(g, marca, y, 10, Color.White);
            Tema.Circulo(g, marca, y, 4, Tema.Marca);
        }

        static void Tarjeta(Graphics g, RectangleF r, string titulo)
        {
            Tema.Redonda(g, r, 12, Tema.Panel);
            Tema.Contorno(g, r, 12, Tema.Linea, 1);
            if (titulo != null) Tema.Titulo(g, titulo, 16, Tema.Texto, new RectangleF(r.X + 20, r.Y + 14, r.Width - 40, 24), StringAlignment.Near);
        }

        static string IconoSeccion(int i)
        {
            return i == Tocar ? "Guitarra" : i == Probar ? "Probar" : i == Jugar ? "Jugar" : i == Controladores ? "Descargar"
                 : i == Teclas ? "Teclado" : "Ajustes";
        }

        // elemento del menú lateral
        void Navegacion(Graphics g, int i, string texto, RectangleF r)
        {
            bool aqui = pagina == i || i == Tocar && pagina == Conexion;
            float a = anim.Hacia("nav" + i, aqui ? 1 : 0, 14);
            float h = Sobre(r);
            Tema.Redonda(g, r, 8, Color.FromArgb((int)(14 * h), 255, 255, 255));
            if (a > 0.02f)
            {
                Tema.Redonda(g, r, 8, Color.FromArgb((int)(40 * a), Tema.Marca));
                Tema.Redonda(g, new RectangleF(r.X, r.Y + 10, 3, r.Height - 20), 1.5f, Color.FromArgb((int)(255 * a), Tema.Marca));
            }
            Color c = Tema.Mezcla(Tema.Tenue, Color.White, Math.Max(a, h * 0.6f));
            Iconos.Dibujar(g, IconoSeccion(i), r.X + 25, r.Y + r.Height / 2, 22, c);
            Tema.Titulo(g, texto, 15, c, new RectangleF(r.X + 46, r.Y, r.Width - 50, r.Height), StringAlignment.Near);
            if (i == Tocar && enlazando)
            {
                anim.Mantener();
                Tema.Circulo(g, r.Right - 16, r.Y + r.Height / 2, 3 + 1.5f * (float)Math.Abs(Math.Sin(anim.Segundos * 5)), Tema.Cian);
            }
            if (i == Controladores && !HayViGEm) Tema.Circulo(g, r.Right - 16, r.Y + r.Height / 2, 4, Tema.Aviso);
            Destello(g, r, 8);
            int n = i;
            Agregar(r, delegate
            {
                if (n == Tocar && ampliado) { ampliado = false; anim.Disparar("pagina"); }
                IrA(n);
            });
        }

        // botón de apagar los controles, al pie del menú
        void BotonPower(Graphics g, RectangleF r, bool activo)
        {
            float h = Sobre(r);
            Tema.Redonda(g, r, 8, Tema.Mezcla(Tema.Control, activo ? Tema.Marca : Tema.Control, h));
            Tema.Contorno(g, r, 8, Tema.Linea, 1);
            Destello(g, r, 8);
            Color c = activo ? Color.White : Tema.Tenue;
            IconoTexto(g, r, "Apagar", L.T("Apagar", "Turn off"), 14, 21, c);
            Ayuda(r, L.T("Apagar los controles de Wii", "Turn the Wii Remotes off"));
            Agregar(r, delegate { gestor.ApagarTodos(); });
        }

        static string Nombre(Estado e)
        {
            return e == null ? L.T("Libre", "Free") : e.Tipo == Instrumento.Guitarra ? L.T("Guitarra", "Guitar")
                 : e.Tipo == Instrumento.GuitarraLive ? L.T("Guitarra Live", "Live guitar")
                 : e.Tipo == Instrumento.Bateria ? L.T("Batería", "Drums") : L.T("Sin instrumento", "No instrument");
        }

        // por donde esta conectado y, si es un control de Wii, su pila
        static void Pila(Graphics g, float x, float y, int porcentaje, string origen)
        {
            Iconos.Dibujar(g, IconoOrigen(origen), x + 5, y + 4, 15, Tema.Tenue);
            if (origen != "Wii") return;
            Color c = porcentaje >= 0 && porcentaje < 25 ? Tema.Aviso : Tema.Bien;
            Tema.Redonda(g, new RectangleF(x + 17, y + 1, 36, 6), 3, Tema.Control);
            if (porcentaje > 0) Tema.Redonda(g, new RectangleF(x + 17, y + 1, 36 * porcentaje / 100f, 6), 3, c);
            Tema.Escribir(g, porcentaje >= 0 ? porcentaje + "%" : "--", 12, false, Tema.Tenue, new RectangleF(x + 56, y - 6, 48, 20), StringAlignment.Near);
        }
    }
}
