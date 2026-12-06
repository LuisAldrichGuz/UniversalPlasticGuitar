using System;
using System.Threading;
using Nefarius.ViGEm.Client;
using Nefarius.ViGEm.Client.Targets;
using Nefarius.ViGEm.Client.Targets.Xbox360;

namespace UniversalPlasticGuitar
{
    // Mando Xbox 360 virtual, uno por jugador. Requiere el controlador ViGEmBus.
    // El modo teclado no usa nada de esta clase.
    //
    // Dos acomodos:
    //  - Clone Hero: el que el juego (v1.1) asigna por defecto a un mando de Xbox; no hay que configurar.
    //  - Estándar: el de una guitarra o batería de Xbox 360, para otros juegos o para asignarlo a mano.
    class MandoXbox : IDisposable
    {
        readonly ViGEmClient cliente;
        readonly IXbox360Controller pad;
        bool conectado;

        public MandoXbox()
        {
            cliente = new ViGEmClient();
            pad = cliente.CreateXbox360Controller();
            pad.AutoSubmitReport = false;
        }

        public void Activar(bool si)
        {
            if (si == conectado) return;
            if (si) pad.Connect(); else pad.Disconnect();
            conectado = si;
            if (si)
            {
                // Windows tarda un momento en dejar listo el mando, y el controlador ignora un reporte igual
                // al anterior: se manda uno distinto y luego el reposo, para que no queden ejes movidos
                Thread.Sleep(250);
                pad.SetAxisValue(Xbox360Axis.LeftThumbX, 1);
                pad.SubmitReport();
                Thread.Sleep(30);
                pad.SetAxisValue(Xbox360Axis.LeftThumbX, 0);
                pad.SubmitReport();
            }
        }

        public void Enviar(Estado e, bool estandar)
        {
            if (!conectado) return;
            bool bateria = e.Tipo == Instrumento.Bateria;
            bool a, b, x, y, lb, rb, lt = false, rt = false;
            short palancaIzquierda = 0, palancaDerecha = 0;

            short palancaIzquierdaY = 0;
            if (e.Tipo == Instrumento.GuitarraLive) // como la guitarra Live de Xbox 360: se asigna en el juego
            {
                a = e.Verde; b = e.Rojo; y = e.Amarillo; x = e.Azul; lb = e.Naranja; rb = e.Pedal;
                palancaIzquierdaY = (short)(e.Arriba ? 32767 : e.Abajo ? -32768 : 0);
                pad.SetAxisValue(Xbox360Axis.RightThumbY, (short)(e.Whammy * 32767 / 100));
                palancaDerecha = (short)(e.Inclinada ? 32767 : 0);
            }
            else if (estandar)
            {
                a = e.Verde; b = e.Rojo; y = e.Amarillo; x = e.Azul;
                // guitarra: naranja = LB. Batería: pedal = LB y platillo naranja = RB
                lb = bateria ? e.Pedal : e.Naranja;
                rb = bateria && e.Naranja;
                if (!bateria) palancaDerecha = (short)(-32768 + e.Whammy * 65535 / 100);
            }
            else
            {
                lt = e.Verde; lb = e.Rojo; rb = e.Amarillo; rt = e.Azul; b = false; y = false;
                // en batería, la fila "Orange" del juego es el pedal; el platillo naranja se asigna aparte
                a = bateria ? e.Pedal : e.Naranja;
                x = bateria ? e.Naranja : e.Pedal;
                palancaIzquierda = (short)(e.Whammy * 32767 / 100);
            }

            pad.SetButtonState(Xbox360Button.A, a);
            pad.SetButtonState(Xbox360Button.B, b);
            pad.SetButtonState(Xbox360Button.X, x);
            pad.SetButtonState(Xbox360Button.Y, y);
            pad.SetButtonState(Xbox360Button.LeftShoulder, lb);
            pad.SetButtonState(Xbox360Button.RightShoulder, rb);
            pad.SetSliderValue(Xbox360Slider.LeftTrigger, (byte)(lt ? 255 : 0));
            pad.SetSliderValue(Xbox360Slider.RightTrigger, (byte)(rt ? 255 : 0));
            // en la guitarra el joystick no mueve arriba/abajo: uno flojo provocaría rasgueos fantasma
            pad.SetButtonState(Xbox360Button.Up, e.Sube);
            pad.SetButtonState(Xbox360Button.Down, e.Baja);
            pad.SetButtonState(Xbox360Button.Left, e.Izquierda);
            pad.SetButtonState(Xbox360Button.Right, e.Derecha);
            pad.SetButtonState(Xbox360Button.Start, e.Mas);
            pad.SetButtonState(Xbox360Button.Back, e.Menos || e.Inclinada);
            pad.SetAxisValue(Xbox360Axis.LeftThumbX, palancaIzquierda);
            pad.SetAxisValue(Xbox360Axis.RightThumbX, palancaDerecha);
            pad.SetAxisValue(Xbox360Axis.LeftThumbY, palancaIzquierdaY);
            if (e.Tipo != Instrumento.GuitarraLive)
                pad.SetAxisValue(Xbox360Axis.RightThumbY, (short)(e.Inclinada ? 32767 : 0)); // inclinación
            pad.SubmitReport();
        }

        public void Dispose()
        {
            try { Activar(false); } catch (Exception) { }
            cliente.Dispose();
        }
    }
}
