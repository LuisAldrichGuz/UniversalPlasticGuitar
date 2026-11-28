using System;
using System.IO;

namespace WiiGuitarLAGG
{
    // Ajustes guardados en %APPDATA%\WiiGuitarLAGG\config.ini
    class Config
    {
        public int Jugador = 1;
        public bool Xbox;
        public bool Inclinar;
        public bool Bandeja;
        public int Umbral = 18;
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
                    if (k == "jugador" && esNumero) c.Jugador = Math.Max(1, Math.Min(4, n));
                    else if (k == "xbox") c.Xbox = v == "1";
                    else if (k == "inclinar") c.Inclinar = v == "1";
                    else if (k == "bandeja") c.Bandeja = v == "1";
                    else if (k == "umbral" && esNumero) c.Umbral = Math.Max(8, Math.Min(28, n));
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
                    "jugador=" + Jugador,
                    "xbox=" + (Xbox ? "1" : "0"),
                    "inclinar=" + (Inclinar ? "1" : "0"),
                    "bandeja=" + (Bandeja ? "1" : "0"),
                    "umbral=" + Umbral,
                    "teclas=" + string.Join(",", Array.ConvertAll(Teclas, delegate(int t) { return t.ToString(); }))
                });
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
