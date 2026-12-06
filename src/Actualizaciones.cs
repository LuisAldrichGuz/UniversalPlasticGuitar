using System;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;

namespace UniversalPlasticGuitar
{
    // Pregunta a GitHub cuál es la última versión publicada. No envía nada del usuario.
    static class Actualizaciones
    {
        const string Consulta = "https://api.github.com/repos/LuisAldrichGuz/UniversalPlasticGuitar/releases/latest";

        public static volatile string Nueva;  // versión más reciente que esta, o null
        public static volatile string Aviso;  // resultado de "Buscar ahora"
        public static volatile bool Buscando;

        // número de versión dentro de la respuesta, sin la "v"
        public static string Etiqueta(string json)
        {
            Match m = Regex.Match(json ?? "", "\"tag_name\"\\s*:\\s*\"[vV]?([0-9]+(?:\\.[0-9]+){0,3})\"");
            return m.Success ? m.Groups[1].Value : null;
        }

        public static bool EsMasNueva(string publicada, string actual)
        {
            Version a, b;
            return Version.TryParse(Completa(publicada), out a) && Version.TryParse(Completa(actual), out b) && a > b;
        }

        // 2, 2.0 y 2.0.0 son la misma versión
        static string Completa(string v)
        {
            if (v == null) return "";
            while (v.Split('.').Length < 4) v += ".0";
            return v;
        }

        public static void Buscar(Action<string> log, bool contar)
        {
            if (Buscando) return;
            Buscando = true;
            if (contar) Aviso = L.T("Buscando...", "Checking...");
            Thread t = new Thread(delegate()
            {
                try
                {
                    ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; // TLS 1.2
                    HttpWebRequest pedido = (HttpWebRequest)WebRequest.Create(Consulta);
                    pedido.UserAgent = "UniversalPlasticGuitar";
                    pedido.Accept = "application/vnd.github+json";
                    pedido.Timeout = 8000;
                    using (WebResponse respuesta = pedido.GetResponse())
                    using (StreamReader lector = new StreamReader(respuesta.GetResponseStream()))
                    {
                        string version = Etiqueta(lector.ReadToEnd());
                        if (EsMasNueva(version, Programa.Version))
                        {
                            Nueva = version;
                            if (contar) Aviso = L.T("Hay una versión nueva: " + version + ".", "There is a new version: " + version + ".");
                            log(L.T("Ya salió la versión " + version + ". Descárgala desde el menú.", "Version " + version + " is out. Download it from the menu."));
                        }
                        else if (contar) Aviso = L.T("Tienes la versión más reciente.", "You have the latest version.");
                    }
                }
                catch (Exception ex)
                {
                    // sin internet no se molesta, salvo que lo hayan pedido
                    if (contar) Aviso = L.T("No pude consultar: ", "Could not check: ") + ex.Message;
                }
                finally { Buscando = false; }
            });
            t.IsBackground = true;
            t.Start();
        }
    }
}
