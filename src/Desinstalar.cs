using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace UniversalPlasticGuitar
{
    // Quita lo que puso el instalador. Los ajustes en %APPDATA% se conservan.
    static class Desinstalar
    {
        const string Lista = "instalado.txt"; // archivos que escribió el instalador
        const string Clave = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\UniversalPlasticGuitar";
        const string Titulo = "Universal Plastic Guitar";

        public static void Ejecutar()
        {
            string carpeta = Application.StartupPath;
            string lista = Path.Combine(carpeta, Lista);
            if (!File.Exists(lista))
            {
                MessageBox.Show(L.T("Esta copia no se puso con el instalador: puedes borrar la carpeta a mano.",
                                    "This copy was not installed with the installer: just delete its folder."), Titulo);
                return;
            }
            bool libre;
            using (Mutex m = new Mutex(true, "UniversalPlasticGuitar_unica", out libre))
            {
                if (!libre) { MessageBox.Show(L.T("Cierra la app antes de desinstalarla.", "Close the app before uninstalling it."), Titulo); return; }
                if (MessageBox.Show(L.T("¿Desinstalar Universal Plastic Guitar? Tus ajustes se conservan.", "Uninstall Universal Plastic Guitar? Your settings are kept."),
                                    Titulo, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                try { Quitar(carpeta, lista); }
                catch (Exception ex) { MessageBox.Show(ex.Message, Titulo); }
            }
        }

        static void Quitar(string carpeta, string lista)
        {
            foreach (Environment.SpecialFolder f in new Environment.SpecialFolder[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.Programs })
            {
                string lnk = Path.Combine(Environment.GetFolderPath(f), "Universal Plastic Guitar.lnk");
                if (File.Exists(lnk)) File.Delete(lnk);
            }
            Registry.CurrentUser.DeleteSubKeyTree(Clave, false);

            string propio = Application.ExecutablePath;
            string raiz = Path.GetFullPath(carpeta).TrimEnd('\\') + "\\";
            foreach (string linea in File.ReadAllLines(lista))
            {
                if (linea.Trim().Length == 0) continue;
                string archivo = Path.GetFullPath(Path.Combine(carpeta, linea));
                if (!archivo.StartsWith(raiz, StringComparison.OrdinalIgnoreCase)) continue; // nada fuera de la carpeta
                if (!string.Equals(archivo, propio, StringComparison.OrdinalIgnoreCase) && File.Exists(archivo)) File.Delete(archivo);
            }
            File.Delete(lista);

            // el programa no puede borrarse mientras corre: lo hace un comando al salir. rmdir solo quita carpetas vacías
            ProcessStartInfo p = new ProcessStartInfo("cmd.exe",
                "/c ping 127.0.0.1 -n 3 > nul & del /f /q \"" + propio + "\" & rmdir \"" + Path.Combine(carpeta, "drivers") + "\" & rmdir \"" + carpeta + "\"");
            p.CreateNoWindow = true;
            p.UseShellExecute = false;
            p.WorkingDirectory = Path.GetTempPath();
            Process.Start(p);
        }
    }
}
