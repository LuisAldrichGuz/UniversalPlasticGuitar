using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Windows.Forms;
using Microsoft.Win32;

namespace UniversalPlasticGuitar
{
    // Instaladores oficiales que vienen dentro de la descarga, en la carpeta "drivers"
    static class Drivers
    {
        public class Paquete
        {
            public string Nombre, Archivo, Huella, Pagina;
        }

        public static readonly Paquete ViGEm = new Paquete
        {
            Nombre = "ViGEmBus 1.22.0",
            Archivo = "ViGEmBus_1.22.0_x64_x86_arm64.exe",
            Huella = "89220a7865076b342892f98865f3499fb7c4cfd673159e89d352c360fd014c6a",
            Pagina = Descargas.ViGEm
        };

        public static readonly Paquete Mapeador = new Paquete
        {
            Nombre = "RB4InstrumentMapper 5.3.0",
            Archivo = "RB4InstrumentMapperInstaller-x64.exe",
            Huella = "a3c63041494b765f7dd968da0a813ca9bdae328128854cca9438e1f4bd1769c4",
            Pagina = Descargas.XboxOne
        };

        static bool vigem, mapeador;
        static DateTime revisado;

        // se vuelve a mirar cada pocos segundos, para ver cuando termina una instalación
        static void Revisar()
        {
            if ((DateTime.Now - revisado).TotalSeconds < 4) return;
            revisado = DateTime.Now;
            using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\ViGEmBus")) vigem = k != null;
            mapeador = Instalado("RB4InstrumentMapper");
        }

        static bool Instalado(string nombre)
        {
            string[] raices = { @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall" };
            foreach (RegistryKey hive in new RegistryKey[] { Registry.LocalMachine, Registry.CurrentUser })
                foreach (string raiz in raices)
                    using (RegistryKey lista = hive.OpenSubKey(raiz))
                    {
                        if (lista == null) continue;
                        foreach (string sub in lista.GetSubKeyNames())
                            using (RegistryKey k = lista.OpenSubKey(sub))
                            {
                                string n = k == null ? null : k.GetValue("DisplayName") as string;
                                if (n != null && n.IndexOf(nombre, StringComparison.OrdinalIgnoreCase) >= 0) return true;
                            }
                    }
            return false;
        }

        public static bool HayViGEm { get { Revisar(); return vigem; } }
        public static bool HayMapeador { get { Revisar(); return mapeador; } }

        public static string Huella(string archivo)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream f = File.OpenRead(archivo))
                return BitConverter.ToString(sha.ComputeHash(f)).Replace("-", "").ToLowerInvariant();
        }

        // abre el instalador incluido, solo si es exactamente el oficial; si falta, lleva a la página de descarga
        public static void Instalar(Paquete p, Action<string> log)
        {
            try
            {
                string ruta = Path.Combine(Application.StartupPath, "drivers", p.Archivo);
                if (!File.Exists(ruta))
                {
                    log(L.T("No encuentro el instalador de " + p.Nombre + " junto a la app. Abro su página de descarga.",
                          "The " + p.Nombre + " installer is not next to the app. Opening its download page."));
                    Process.Start(p.Pagina);
                    return;
                }
                if (Huella(ruta) != p.Huella)
                {
                    log(L.T("El instalador de " + p.Nombre + " no coincide con el oficial: no lo abro. Descárgalo de su página.",
                          "The " + p.Nombre + " installer does not match the official one: not opening it. Download it from its page."));
                    Process.Start(p.Pagina);
                    return;
                }
                Process.Start(new ProcessStartInfo(ruta) { UseShellExecute = true });
                log(L.T("Instalador de " + p.Nombre + " abierto. Sigue sus pasos.", p.Nombre + " installer opened. Follow its steps."));
                revisado = DateTime.MinValue;
            }
            catch (System.ComponentModel.Win32Exception) { log(L.T("Instalación cancelada.", "Installation cancelled.")); }
            catch (Exception ex) { log(L.T("No pude abrir el instalador: ", "Could not open the installer: ") + ex.Message); }
        }
    }
}
