using System.Globalization;

namespace UniversalPlasticGuitar
{
    // Los dos idiomas de la app, escritos juntos donde se usan: L.T("Hola", "Hello")
    static class L
    {
        public static volatile bool Ingles = DelSistema();

        public static bool DelSistema()
        {
            return CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "es";
        }

        public static string T(string es, string en) { return Ingles ? en : es; }
    }
}
