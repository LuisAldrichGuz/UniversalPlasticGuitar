using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace UniversalPlasticGuitar
{
    // El texto de un reporte de instrumento, sin datos personales
    static class Reporte
    {
        const int LargoDireccion = 7000; // direcciones más largas las rechaza el sitio

        // quita direcciones Bluetooth, correos y el nombre de la carpeta del usuario
        public static string Limpiar(string s, string carpeta, string usuario)
        {
            if (!string.IsNullOrEmpty(carpeta)) s = Regex.Replace(s, Regex.Escape(carpeta), "%USERPROFILE%", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"\b[0-9A-Fa-f]{2}([:-][0-9A-Fa-f]{2}){5}\b", "(dirección)");
            s = Regex.Replace(s, @"\b(?=[0-9A-Fa-f]*[A-Fa-f])[0-9A-Fa-f]{12}\b", "(dirección)");
            s = Regex.Replace(s, @"[\w.+-]+@[\w-]+\.[\w.]+", "(correo)");
            if (!string.IsNullOrEmpty(usuario) && usuario.Length > 2)
                s = Regex.Replace(s, @"\b" + Regex.Escape(usuario) + @"\b", "(usuario)", RegexOptions.IgnoreCase);
            return s;
        }

        public static string Limpiar(string s)
        {
            return Limpiar(s, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), Environment.UserName);
        }

        // instrumentos y mandos que Windows ve, para poder agregar modelos que la app aún no conoce
        public static List<string> Dispositivos()
        {
            List<string> res = new List<string>();
            foreach (string ruta in Hid.Rutas())
            {
                int vid, pid;
                if (!Hid.VidPid(ruta, out vid, out pid)) continue;
                Modelo m = Protocolos.Buscar(vid, pid);
                if (!Hid.EsWiimote(vid, pid) && m == null && !Hid.EsDeJuego(ruta)) continue;
                string linea = "HID VID_" + vid.ToString("X4") + " PID_" + pid.ToString("X4") + " rev " + Hid.Revision(ruta).ToString("X4")
                             + (m != null ? " (" + m.Nombre + ")" : Hid.EsWiimote(vid, pid) ? " (Wii Remote)" : "");
                if (!res.Contains(linea)) res.Add(linea);
            }
            res.AddRange(DispositivoXInput.Presentes());
            string one = Hid.UsbPresente(Protocolos.XboxOne);
            if (one != null) res.Add("USB Xbox One: " + one.Split('\\')[1]);
            return res;
        }

        static string Windows()
        {
            using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
            {
                int compilacion;
                if (k != null && int.TryParse(k.GetValue("CurrentBuildNumber") as string, out compilacion))
                    return "Windows " + (compilacion >= 22000 ? "11" : "10") + " (build " + compilacion + ")";
            }
            return "Windows " + Environment.OSVersion.Version;
        }

        public static string Titulo(string instrumento)
        {
            return L.T("Reporte de instrumento: ", "Instrument report: ") + instrumento;
        }

        public static string Cuerpo(string instrumento, string salida, bool vigem, Prueba p, string origen, IList<string> dispositivos, IList<string> registro)
        {
            StringBuilder s = new StringBuilder();
            s.AppendLine("### " + L.T("Qué pasa (escríbelo aquí)", "What happens (write it here)"));
            s.AppendLine();
            s.AppendLine();
            s.AppendLine("### " + L.T("Equipo", "Setup"));
            s.AppendLine("- " + L.T("Instrumento: ", "Instrument: ") + instrumento);
            s.AppendLine("- Universal Plastic Guitar " + Programa.Version);
            s.AppendLine("- " + Windows());
            s.AppendLine("- " + L.T("Salida: ", "Output: ") + salida);
            s.AppendLine("- ViGEmBus: " + (vigem ? L.T("instalado", "installed") : L.T("sin instalar", "not installed")));
            s.AppendLine();
            if (p != null)
            {
                List<string> si = new List<string>(), no = new List<string>();
                foreach (int id in Prueba.Controles(p.Tipo)) (p.Visto(id) ? si : no).Add(Prueba.Nombre(p.Tipo, id, origen));
                s.AppendLine("### " + L.T("Prueba de botones", "Button test"));
                s.AppendLine("- " + L.T("Responden: ", "Working: ") + (si.Count > 0 ? string.Join(", ", ToArray(si)) : "-"));
                s.AppendLine("- " + L.T("Sin respuesta: ", "No response: ") + (no.Count > 0 ? string.Join(", ", ToArray(no)) : "-"));
                s.AppendLine();
            }
            s.AppendLine("### " + L.T("Dispositivos de juego", "Game devices"));
            if (dispositivos.Count == 0) s.AppendLine("- " + L.T("ninguno", "none"));
            foreach (string d in dispositivos) s.AppendLine("- " + d);
            s.AppendLine();
            s.AppendLine("### " + L.T("Registro", "Log"));
            s.AppendLine("```");
            for (int i = Math.Max(0, registro.Count - 25); i < registro.Count; i++) s.AppendLine(registro[i]);
            s.AppendLine("```");
            return s.ToString().Replace("\r\n", "\n");
        }

        static string[] ToArray(List<string> l) { return l.ToArray(); }

        // dirección del formulario de issue ya llenado; si es muy larga se recorta el final del texto
        public static string Direccion(string titulo, string cuerpo)
        {
            string inicio = Descargas.Proyecto + "/issues/new?title=" + Uri.EscapeDataString(titulo) + "&body=";
            while (cuerpo.Length > 0 && inicio.Length + Uri.EscapeDataString(cuerpo).Length > LargoDireccion)
                cuerpo = cuerpo.Substring(0, cuerpo.Length * 9 / 10);
            return inicio + Uri.EscapeDataString(cuerpo);
        }
    }

    // vista previa: el usuario lee todo antes de que salga de su PC
    partial class Ventana
    {
        string reporte, tituloReporte; // texto en revisión; null = cerrado
        float desplazado;

        void AbrirReporte()
        {
            Estado e = De(elegido);
            Dispositivo d = Elegido();
            bool hay = e != null && e.Tipo != Instrumento.Ninguno;
            string instrumento = !hay ? L.T("no detectado", "not detected") : d != null ? d.Detalle : Nombre(e) + " (" + e.Origen + ")";
            string salida = config.Xbox ? L.T("mando virtual", "virtual gamepad") : L.T("teclado (jugador 1)", "keyboard (player 1)");
            List<string> dispositivos;
            try { dispositivos = demo ? new List<string> { "HID VID_057E PID_0306 rev 0100 (Wii Remote)" } : Reporte.Dispositivos(); }
            catch (Exception ex) { dispositivos = new List<string> { "(" + ex.Message + ")" }; }
            Prueba p = hay && pruebas[elegido].De == e ? pruebas[elegido] : null;
            string texto = Reporte.Cuerpo(instrumento, salida, HayViGEm, p, hay ? e.Origen : "", dispositivos, mensajes);
            tituloReporte = Reporte.Titulo(instrumento);
            reporte = demo ? texto : Reporte.Limpiar(texto);
            desplazado = 0;
        }

        void VistaReporte(Graphics g)
        {
            zonas.Clear(); // lo de atrás no responde mientras tanto
            conAyuda.Clear();
            ayudaTexto = null;
            using (SolidBrush b = new SolidBrush(Color.FromArgb(205, 0, 0, 0))) g.FillRectangle(b, -2000, -2000, 6000, 6000);
            RectangleF carta = new RectangleF(140, 52, 760, 660);
            Tarjeta(g, carta, null);
            Tema.Titulo(g, L.T("Revisa antes de enviar", "Review before sending"), 20, Tema.Texto, new RectangleF(164, 68, 500, 28), StringAlignment.Near);
            Tema.Parrafo(g, L.T("Nada se publica hasta que tú lo envíes en GitHub. Lo que publiques ahí es visible para todos.",
                                "Nothing is posted until you submit it on GitHub. What you post there is public."),
                         13, Tema.Gris, new RectangleF(164, 98, 712, 44));

            RectangleF caja = new RectangleF(160, 150, 720, 496);
            Tema.Redonda(g, caja, 8, Tema.Fondo);
            GraphicsState antes = g.Save();
            g.SetClip(RectangleF.Inflate(caja, -6, -6), CombineMode.Intersect);
            using (Font f = new Font("Consolas", 12, FontStyle.Regular, GraphicsUnit.Pixel))
            using (SolidBrush b = new SolidBrush(Tema.Gris))
            {
                float alto = g.MeasureString(reporte, f, (int)caja.Width - 28).Height;
                desplazado = Math.Min(desplazado, Math.Max(0, alto - caja.Height + 24));
                g.DrawString(reporte, f, b, new RectangleF(caja.X + 14, caja.Y + 12 - desplazado, caja.Width - 28, alto + 20));
                if (alto > caja.Height - 24)
                {
                    float barra = (caja.Height - 16) * caja.Height / (alto + 24);
                    float y = caja.Y + 8 + (caja.Height - 16 - barra) * desplazado / (alto - caja.Height + 24);
                    Tema.Redonda(g, new RectangleF(caja.Right - 10, y, 4, barra), 2, Tema.Linea);
                }
            }
            g.Restore(antes);

            BotonIcono(g, new RectangleF(160, 660, 56, 38), "Cerrar", null, L.T("Cancelar", "Cancel"), false, false, delegate { reporte = null; });
            BotonIcono(g, new RectangleF(226, 660, 56, 38), "Copiar", null, L.T("Copiar el texto", "Copy the text"), false, false, delegate
            {
                try { Clipboard.SetText(reporte.Replace("\n", "\r\n")); Log(L.T("Reporte copiado.", "Report copied.")); }
                catch (Exception ex) { Log(L.T("No pude copiar: ", "Could not copy: ") + ex.Message); }
            });
            BotonIcono(g, new RectangleF(670, 660, 210, 38), "Github", L.T("Enviar", "Send"), L.T("Abrir en GitHub", "Open on GitHub"), true, false, delegate
            {
                Abrir(Reporte.Direccion(tituloReporte, reporte));
                reporte = null;
            });
        }
    }
}
