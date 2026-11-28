using Microsoft.Win32;

namespace WiiGuitarLAGG
{
    // Enlaces a lo que hace falta instalar y comprobación del controlador
    static class Descargas
    {
        public const string ViGEm = "https://github.com/nefarius/ViGEmBus/releases/latest";
        public const string CloneHero = "https://clonehero.net";
        public const string Proyecto = "https://github.com/LuisAldrichGuz/WiiGuitarLAGG";

        static bool? vigem;
        static System.DateTime revisado;

        // se vuelve a mirar cada pocos segundos, por si se instala con la app abierta
        public static bool HayViGEm
        {
            get
            {
                if (vigem == null || (System.DateTime.Now - revisado).TotalSeconds > 5)
                {
                    using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\ViGEmBus"))
                        vigem = k != null;
                    revisado = System.DateTime.Now;
                }
                return vigem.Value;
            }
        }
    }
}
