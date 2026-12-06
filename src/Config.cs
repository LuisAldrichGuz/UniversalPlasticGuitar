using System;
using System.IO;

namespace UniversalPlasticGuitar
{
    // Ajustes guardados en %APPDATA%\UniversalPlasticGuitar\config.ini
    class Config
    {
        public bool Xbox; // falso: jugador 1 con teclado y los demás con mando virtual
        public bool Inclinar = true;
        public bool Bandeja;
        public bool Convertir; // convertir también los instrumentos USB y Xbox que el juego ya lee solo
        public bool Estandar; // mando virtual con el acomodo de guitarra de Xbox en vez del de Clone Hero
        public int Umbral = 17;
        public int Apagado = 5; // minutos sin uso para apagar el control; 0 = nunca
        public int VentanaAncho, VentanaAlto; // tamaño elegido por el usuario; 0 = automático
        public bool Maximizada;
        public bool Actualizar = true;      // avisar cuando salga una versión nueva
        public string Idioma = "";          // "es", "en" o vacío: el de Windows
        public string RutaCloneHero = "", RutaYarg = ""; // elegidas a mano
        public int[] Teclas = (int[])Teclado.PorDefecto.Clone();

        public static string Carpeta
        {
            get { return Path.Combine(Datos, "UniversalPlasticGuitar"); }
        }

        static string Datos { get { return Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData); } }
        static string Archivo { get { return Path.Combine(Carpeta, "config.ini"); } }

        // la app antes se llamaba WiiGuitar LAGG: la primera vez se traen sus ajustes
        static void TraerAjustesAnteriores()
        {
            string anterior = Path.Combine(Datos, "WiiGuitarLAGG", "config.ini");
            if (File.Exists(Archivo) || !File.Exists(anterior)) return;
            Directory.CreateDirectory(Carpeta);
            File.Copy(anterior, Archivo);
        }

        public static Config Cargar()
        {
            Config c = new Config();
            try
            {
                TraerAjustesAnteriores();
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
                    else if (k == "convertir") c.Convertir = v == "1";
                    else if (k == "estandar") c.Estandar = v == "1";
                    else if (k == "maximizada") c.Maximizada = v == "1";
                    else if (k == "actualizar") c.Actualizar = v == "1";
                    else if (k == "idioma") c.Idioma = v == "es" || v == "en" ? v : "";
                    else if (k == "clonehero") c.RutaCloneHero = v;
                    else if (k == "yarg") c.RutaYarg = v;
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
                    "convertir=" + (Convertir ? "1" : "0"),
                    "estandar=" + (Estandar ? "1" : "0"),
                    "umbral=" + Umbral,
                    "apagado=" + Apagado,
                    "ancho=" + VentanaAncho,
                    "alto=" + VentanaAlto,
                    "maximizada=" + (Maximizada ? "1" : "0"),
                    "actualizar=" + (Actualizar ? "1" : "0"),
                    "idioma=" + Idioma,
                    "clonehero=" + RutaCloneHero,
                    "yarg=" + RutaYarg,
                    "teclas=" + string.Join(",", Array.ConvertAll(Teclas, delegate(int t) { return t.ToString(); }))
                });
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
