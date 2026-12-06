using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace UniversalPlasticGuitar
{
    // Ventana sin la barra de Windows: la app dibuja sus propios botones. Se conservan los bordes
    // invisibles del sistema, así siguen funcionando cambiar el tamaño, acoplar a un lado, la sombra
    // y las esquinas redondeadas.
    partial class Ventana
    {
        const int WM_SIZE = 0x05, WM_NCCALCSIZE = 0x83, WM_NCHITTEST = 0x84;
        const int HTCLIENT = 1, HTCAPTION = 2, HTTOP = 12, HTTOPLEFT = 13, HTTOPRIGHT = 14;

        [StructLayout(LayoutKind.Sequential)]
        struct BORDES { public int Izquierda, Arriba, Derecha, Abajo; }

        [DllImport("user32.dll")]
        static extern bool IsZoomed(IntPtr h);
        [DllImport("user32.dll")]
        static extern int GetSystemMetrics(int cual);

        static int Grosor { get { return GetSystemMetrics(33) + GetSystemMetrics(92); } } // borde del sistema

        // el tamaño de la ventana ya no incluye la barra de título
        protected override Size SizeFromClientSize(Size cliente)
        {
            Size con = base.SizeFromClientSize(cliente);
            Size marco = base.SizeFromClientSize(Size.Empty);
            return new Size(con.Width, cliente.Height + marco.Width / 2);
        }

        Size clienteNormal; // último tamaño visto sin maximizar ni minimizar

        // al restaurar, WinForms calcula el alto como si hubiera barra de título: se corrige
        protected override void SetBoundsCore(int x, int y, int ancho, int alto, BoundsSpecified cuales)
        {
            if (WindowState == FormWindowState.Normal && !clienteNormal.IsEmpty && alto == base.SizeFromClientSize(clienteNormal).Height)
                alto = SizeFromClientSize(clienteNormal).Height;
            base.SetBoundsCore(x, y, ancho, alto, cuales);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_SIZE && m.WParam == IntPtr.Zero) // SIZE_RESTORED
            {
                base.WndProc(ref m);
                if (WindowState == FormWindowState.Normal) clienteNormal = ClientSize;
                return;
            }
            if (m.Msg == WM_NCCALCSIZE && m.WParam != IntPtr.Zero)
            {
                BORDES propuesta = (BORDES)Marshal.PtrToStructure(m.LParam, typeof(BORDES));
                base.WndProc(ref m);
                BORDES r = (BORDES)Marshal.PtrToStructure(m.LParam, typeof(BORDES));
                // maximizada, Windows la saca un poco de la pantalla: se compensa arriba
                r.Arriba = propuesta.Arriba + (IsZoomed(Handle) ? Grosor : 0);
                Marshal.StructureToPtr(r, m.LParam, false);
                return;
            }
            base.WndProc(ref m);
            if (m.Msg != WM_NCHITTEST || m.Result.ToInt64() != HTCLIENT) return;

            long lp = m.LParam.ToInt64();
            Point p = PointToClient(new Point((short)(lp & 0xFFFF), (short)((lp >> 16) & 0xFFFF)));
            int borde = Math.Max(4, Grosor / 2);
            if (WindowState == FormWindowState.Normal && p.Y < borde)
                m.Result = (IntPtr)(p.X < borde * 3 ? HTTOPLEFT : p.X > ClientSize.Width - borde * 3 ? HTTOPRIGHT : HTTOP);
            else
            {
                // la franja de arriba, donde no hay botones, sirve para arrastrar la ventana
                PointF l = Logico(p);
                if (l.Y < 76 && !HayZona(l)) m.Result = (IntPtr)HTCAPTION;
            }
        }

        // minimizar, maximizar y cerrar, en la esquina de la ventana
        void BotonesVentana(Graphics g)
        {
            bool real = !demo && ejemplos == null;
            float derecha = real ? (ClientSize.Width - margen.X) / escala : Ancho;
            float arriba = real ? -margen.Y / escala : 0;
            for (int i = 0; i < 3; i++)
            {
                int cual = i;
                RectangleF r = new RectangleF(derecha - 46 * (3 - i), arriba, 46, 32);
                float h = Sobre(r);
                if (h > 0.01f)
                    using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(h * (i == 2 ? 255 : 30)), i == 2 ? Tema.Marca : Color.White)))
                        g.FillRectangle(b, r);
                float x = r.X + r.Width / 2, y = r.Y + r.Height / 2;
                using (Pen p = new Pen(Tema.Mezcla(Tema.Tenue, Color.White, h), 1.4f))
                {
                    if (i == 0) g.DrawLine(p, x - 5, y, x + 5, y);
                    else if (i == 2) { g.DrawLine(p, x - 5, y - 5, x + 5, y + 5); g.DrawLine(p, x - 5, y + 5, x + 5, y - 5); }
                    else if (WindowState == FormWindowState.Maximized)
                    {
                        g.DrawRectangle(p, x - 5, y - 2.5f, 7.5f, 7.5f);
                        g.DrawLines(p, new PointF[] { new PointF(x - 2, y - 2.5f), new PointF(x - 2, y - 5), new PointF(x + 5, y - 5), new PointF(x + 5, y + 2), new PointF(x + 2.5f, y + 2) });
                    }
                    else g.DrawRectangle(p, x - 5, y - 5, 10, 10);
                }
                Agregar(r, delegate
                {
                    if (cual == 0) WindowState = FormWindowState.Minimized;
                    else if (cual == 1) WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
                    else Close();
                });
            }
        }
    }
}
