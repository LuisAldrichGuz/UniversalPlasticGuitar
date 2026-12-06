using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace UniversalPlasticGuitar
{
    // Comprueba la lectura de cada instrumento con informes armados según la documentación.
    // No reemplaza probar con el aparato real.  Uso: UniversalPlasticGuitar.exe --probar resultado.txt
    static class Pruebas
    {
        static readonly StringBuilder informe = new StringBuilder();
        static int total, fallos;

        static string Pulsado(Estado e)
        {
            List<string> p = new List<string>();
            if (e.Verde) p.Add("V");
            if (e.Rojo) p.Add("R");
            if (e.Amarillo) p.Add("A");
            if (e.Azul) p.Add("Z");
            if (e.Naranja) p.Add("N");
            if (e.Pedal) p.Add("P");
            if (e.Arriba) p.Add("arriba");
            if (e.Abajo) p.Add("abajo");
            if (e.Mas) p.Add("+");
            if (e.Menos) p.Add("-");
            if (e.Whammy > 0) p.Add("w" + e.Whammy);
            return string.Join(" ", p.ToArray());
        }

        static void Revisar(string nombre, string esperado, int inclinacionEsperada, Estado e, int inclinacion)
        {
            total++;
            string visto = Pulsado(e);
            bool bien = visto == esperado && inclinacion == inclinacionEsperada;
            if (!bien) fallos++;
            informe.AppendLine((bien ? "bien  " : "FALLA ") + nombre + ": [" + visto + "] inclinación " + inclinacion
                               + (bien ? "" : "   se esperaba [" + esperado + "] " + inclinacionEsperada));
        }

        // informe HID de largo dado; pares posición, valor sobre el reposo
        static byte[] Hid_(int largo, byte[] reposo, params int[] pares)
        {
            byte[] r = new byte[largo];
            Array.Copy(reposo, r, reposo.Length);
            for (int i = 0; i + 1 < pares.Length; i += 2) r[pares[i]] = (byte)pares[i + 1];
            return r;
        }

        static void Usb(string nombre, Protocolo p, byte[] r, string esperado, int inclinacion)
        {
            Estado e = new Estado();
            int n = Protocolos.Leer(p, r, e);
            Revisar(nombre, esperado, inclinacion, e, n);
        }

        static void Xbox(string nombre, Protocolo p, PadX pad, string esperado, int inclinacion)
        {
            Estado e = new Estado();
            int n = Protocolos.Leer(p, pad, e);
            Revisar(nombre, esperado, inclinacion, e, n);
        }

        static PadX Pad(int botones, int lx = 0, int ly = 0, int rx = 0, int ry = 0)
        {
            PadX m = new PadX();
            m.Botones = (ushort)botones; m.LX = (short)lx; m.LY = (short)ly; m.RX = (short)rx; m.RY = (short)ry;
            return m;
        }

        public static int Ejecutar(string archivo)
        {
            // reposo de cada familia
            byte[] ps3gh = { 0, 0, 0, 0x1F, 0x80, 0x80, 0x80, 0x80, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0x00, 0x02 };
            byte[] ps3 = { 0, 0, 0, 0x08, 0x80, 0x80, 0x7F, 0x80 };
            byte[] live = { 0, 0, 0, 0x0F, 0x80, 0x80, 0x80, 0x80, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0x80, 0 };
            byte[] ps4 = { 1, 0x80, 0x80, 0x80, 0x80, 0x08 };
            byte[] ps4live = { 1, 0, 0x80, 0x80, 0x80, 0x08, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1 };
            byte[] ps5 = { 1, 0x80, 0x80, 0, 0, 0, 0, 0, 0x08 };
            byte[] santroller = { 1, 0, 0, 0x08, 0, 0x80 };

            Usb("GH PS3 en reposo", Protocolo.Ps3Gh, Hid_(28, ps3gh), "", 0);
            Usb("GH PS3 verde+amarillo, rasgueo abajo", Protocolo.Ps3Gh, Hid_(28, ps3gh, 1, 0x03, 3, 4), "V A abajo", 0);
            Usb("GH PS3 azul+naranja, whammy e inclinada", Protocolo.Ps3Gh, Hid_(28, ps3gh, 1, 0x18, 6, 0xFF, 20, 0x80, 21, 0x01), "Z N w100", 30);
            Usb("RB PS3 rojo+azul, start", Protocolo.Ps3Rb, Hid_(28, ps3, 1, 0x05, 2, 0x02), "R Z +", 0);
            Usb("RB PS3 amarillo inclinada", Protocolo.Ps3Rb, Hid_(28, ps3, 1, 0x28), "A", 30);
            Usb("RB PS4 solo naranja, whammy", Protocolo.Ps4Rb, Hid_(64, ps4, 47, 0x10, 44, 0xFF, 45, 0xFF), "N w100", 30);
            Usb("Riffmaster PS5 verde, rasgueo arriba, select", Protocolo.Ps5Rb, Hid_(64, ps5, 43, 0x01, 8, 0x00, 9, 0x10), "V arriba -", 0);
            Usb("Live PS3 en reposo", Protocolo.Ps3Live, Hid_(28, live), "", 0);
            Usb("Live PS3 negro1+blanco3, rasgueo, hero", Protocolo.Ps3Live, Hid_(28, live, 1, 0x22, 5, 0x00, 2, 0x01), "V P arriba -", 0);
            Usb("Live PS3 blanco1+blanco2, whammy, inclinada", Protocolo.Ps3Live, Hid_(28, live, 1, 0x11, 7, 0xFF, 20, 0xFF), "Z N w100", 30);
            Usb("Live PS4 en reposo", Protocolo.Ps4Live, Hid_(64, ps4live), "", 0);
            Usb("Live PS4 negro2+negro3, rasgueo abajo, pausa", Protocolo.Ps4Live, Hid_(64, ps4live, 5, 0xC8, 2, 0xFF, 6, 0x20), "R A abajo +", 0);
            Usb("Live PS4 receptor sin guitarra", Protocolo.Ps4Live, Hid_(64, ps4live, 25, 0), "", -2);
            Usb("Santroller Live negro1+blanco1, start", Protocolo.SantrollerLive, Hid_(6, santroller, 1, 0x89), "V Z +", 0);
            Usb("Batería GH PS3 rojo+naranja+pedal", Protocolo.Ps3BateriaGh, Hid_(28, ps3, 1, 0x34), "R N P", 0);
            Usb("Batería RB PS3 platillo amarillo", Protocolo.Ps3BateriaRb, Hid_(28, ps3, 1, 0x08, 2, 0x08, 3, 0), "A", 0);
            Usb("Batería RB PS4 platillo verde y pedal", Protocolo.Ps4BateriaRb, Hid_(64, ps4, 49, 90, 6, 0x01), "V P", 0);

            const int A = 0x1000, B = 0x2000, X = 0x4000, Y = 0x8000, LB = 0x0100, RB = 0x0200, Start = 0x10, Back = 0x20;
            Xbox("360 GH en reposo", Protocolo.XboxGh, Pad(0, 0, 0, -32768), "", 0);
            Xbox("360 GH verde+amarillo+naranja, whammy", Protocolo.XboxGh, Pad(A | Y | LB, 0, 0, 32767), "V A N w100", 0);
            Xbox("360 RB azul, arriba, inclinada", Protocolo.XboxRb, Pad(X | 1, 0, 0, -32768, 32767), "Z arriba", 30);
            Xbox("360 Live negro1+blanco1, hero, whammy", Protocolo.XboxLive, Pad(A | X | Back, 0, 0, 0, 32767), "V Z - w100", 0);
            Xbox("360 Live negro3+blanco3, rasgueo, inclinada", Protocolo.XboxLive, Pad(Y | RB, 0, -32000, 32767, 0), "A P abajo", 30);
            Xbox("360 batería GH naranja+pedal", Protocolo.XboxBateriaGh, Pad(RB | LB), "N P", 0);
            Xbox("360 batería RB rojo+pedal, start", Protocolo.XboxBateriaRb, Pad(B | LB | Start), "R P +", 0);

            // reconocimiento de instrumentos
            Reconocer("6 trastes de 360", 7, 0x001C, false, Protocolo.XboxLive);
            Reconocer("Guitar Hero de 360", 7, 0x000C, false, Protocolo.XboxGh);
            Reconocer("Rock Band de 360", 6, 0x000A, false, Protocolo.XboxRb);
            Reconocer("batería Rock Band 2", 8, 0x0001, false, Protocolo.XboxBateriaRb);
            Reconocer("batería Guitar Hero", 8, 0x000C, false, Protocolo.XboxBateriaGh);
            Reconocer("un mando normal (y los virtuales) se ignora", 1, 0, false, null);
            Ruta("USB", @"\\?\hid#vid_12ba&pid_074b#8&1#{x}", 0x12BA, 0x074B);
            Ruta("Bluetooth", @"\\?\hid#{00001124}_vid&0002057e_pid&0306#a&1#{x}", 0x057E, 0x0306);
            Ruta("Bluetooth LE", @"\\?\hid#{00001812}_dev_vid&021209_pid&2885_rev&0700#9&1#{x}", 0x1209, 0x2885);

            // versiones, reportes y prueba de botones
            Afirmar("avisa solo de versiones más nuevas", Actualizaciones.EsMasNueva("2.1", "2.0") && !Actualizaciones.EsMasNueva("2.0.0", "2.0")
                    && !Actualizaciones.EsMasNueva("1.2.0", "2.0") && !Actualizaciones.EsMasNueva(null, "2.0"));
            Afirmar("lee la versión publicada", Actualizaciones.Etiqueta("{\"tag_name\": \"v2.1.0\"}") == "2.1.0" && Actualizaciones.Etiqueta("{}") == null);
            string limpio = Reporte.Limpiar(@"C:\Users\ana\x 00:1F:32:AA:BB:CC 001F32AABBCC ana@correo.com ana", @"C:\Users\ana", "ana");
            Afirmar("el reporte no lleva datos personales", !limpio.Contains("ana") && !limpio.Contains("00:1F") && !limpio.Contains("001F32AABBCC"));
            Afirmar("el enlace del reporte cabe", Reporte.Direccion("t", new string('á', 9000)).Length <= 7000);
            Prueba p = new Prueba();
            Estado e = new Estado();
            e.Tipo = Instrumento.Guitarra;
            p.Actualizar(e, 1);
            e.Verde = true;
            p.Actualizar(e, 2);
            Afirmar("la prueba marca el botón presionado", p.Visto(0) && !p.Visto(1) && !p.Atorado(0, 3));
            p.Actualizar(e, 12);
            Afirmar("la prueba avisa de un botón atorado", p.Atorado(0, 12));
            e.Verde = false;
            p.Actualizar(e, 13);
            Afirmar("al soltarlo queda como bueno", !p.Atorado(0, 13) && p.Visto(0) && p.Respondieron() == 1);

            Toque t = new Toque();
            Afirmar("un golpe cortísimo se sostiene", t.Leer(true, 1000) && t.Leer(false, 1010) && t.Leer(false, 1030) && !t.Leer(false, 1040));
            t = new Toque();
            t.Leer(true, 2000); t.Leer(false, 2010);
            Afirmar("dos golpes seguidos cuentan aparte", !t.Leer(true, 2020) && t.Leer(false, 2030) && !t.Leer(false, 2070));
            t = new Toque();
            Afirmar("un parche sostenido sigue presionado", t.Leer(true, 3000) && t.Leer(true, 3200) && !t.Leer(false, 3210));

            informe.AppendLine();
            informe.AppendLine(total - fallos + " de " + total + " comprobaciones bien.");
            File.WriteAllText(archivo, informe.ToString(), Encoding.UTF8);
            return fallos == 0 ? 0 : 1;
        }

        static void Afirmar(string nombre, bool bien)
        {
            total++;
            if (!bien) fallos++;
            informe.AppendLine((bien ? "bien  " : "FALLA ") + nombre);
        }

        static void Reconocer(string nombre, byte subtipo, ushort banderas, bool sinEjes, Protocolo? esperado)
        {
            total++;
            Protocolo? p = DispositivoXInput.Clasificar(subtipo, banderas, sinEjes, 0);
            if (p != esperado) fallos++;
            informe.AppendLine((p == esperado ? "bien  " : "FALLA ") + "reconoce " + nombre);
        }

        static void Ruta(string nombre, string ruta, int vid, int pid)
        {
            total++;
            int v, p;
            bool bien = Hid.VidPid(ruta, out v, out p) && v == vid && p == pid;
            if (!bien) fallos++;
            informe.AppendLine((bien ? "bien  " : "FALLA ") + "identificador " + nombre);
        }
    }
}
