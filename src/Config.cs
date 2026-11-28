using System;
using System.IO;

namespace WiiGuitarLAGG
{
    // Ajustes guardados en %APPDATA%\WiiGuitarLAGG\config.ini
    class Config
    {
        public bool Xbox; // falso: jugador 1 con teclado y los demás con mando virtual
        public bool Inclinar = true;
        public bool Bandeja;
        public bool Estandar; // mando virtual con el acomodo de guitarra de Xbox en vez del de Clone Hero
        public int Umbral = 17;
        public int Apagado = 5; // minutos sin uso para apagar el control; 0 = nunca
        public int VentanaAncho, VentanaAlto; // tamaño elegido por el usuario; 0 = automático
        public bool Maximizada;
        public int[] Teclas = (int[])Teclado.PorDefecto.Clone();

        public static string Carpeta
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "WiiGuitarLAGG"); }
        }

        static string Archivo { get { return Path.Combine(Carpeta, "config.ini"); } }

        public static Config Cargar()
        {
            Config c = new Config();
            try
            {
                if (!File.Exists(Archivo)) return c;
                foreach (string linea in File.ReadAllLines(Archivo))
                {
                    int i = linea.IndexOf('=');
                    if (i < 1) continue;
                    string k = linea.Substring(0, i).Trim(), v = linea.Substring(i + 1).Trim();
                    int n;
                    bool esNumero = int.TryParse(v, out n);
                    if (k == "xbox") c.Xbox = v == "1";
                    else if (k == "inclinar") c.Inclinar = v == "1";
                    else if (k == "bandeja") c.Bandeja = v == "1";
                    else if (k == "estandar") c.Estandar = v == "1";
                    else if (k == "maximizada") c.Maximizada = v == "1";
                    else if (k == "ancho" && esNumero) c.VentanaAncho = Math.Max(0, n);
                    else if (k == "alto" && esNumero) c.VentanaAlto = Math.Max(0, n);
                    else if (k == "umbral" && esNumero) c.Umbral = Math.Max(8, Math.Min(28, n));
                    else if (k == "apagado" && esNumero) c.Apagado = Math.Max(0, Math.Min(60, n));
                    else if (k == "teclas")
                    {
                        string[] partes = v.Split(',');
                        for (int t = 0; t < partes.Length && t < c.Teclas.Length; t++)
                            if (int.TryParse(partes[t], out n) && n > 0 && n < 0x200) c.Teclas[t] = n;
                    }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return c;
        }

        public void Guardar()
        {
            try
            {
                Directory.CreateDirectory(Carpeta);
                File.WriteAllLines(Archivo, new string[]
                {
                    "xbox=" + (Xbox ? "1" : "0"),
                    "inclinar=" + (Inclinar ? "1" : "0"),
                    "bandeja=" + (Bandeja ? "1" : "0"),
                    "estandar=" + (Estandar ? "1" : "0"),
                    "umbral=" + Umbral,
                    "apagado=" + Apagado,
                    "ancho=" + VentanaAncho,
                    "alto=" + VentanaAlto,
                    "maximizada=" + (Maximizada ? "1" : "0"),
                    "teclas=" + string.Join(",", Array.ConvertAll(Teclas, delegate(int t) { return t.ToString(); }))
                });
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
