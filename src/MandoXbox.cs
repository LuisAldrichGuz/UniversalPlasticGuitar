using System;
using Nefarius.ViGEm.Client;
using Nefarius.ViGEm.Client.Targets;
using Nefarius.ViGEm.Client.Targets.Xbox360;

namespace WiiGuitarLAGG
{
    // Mando Xbox 360 virtual, uno por jugador. Requiere el controlador ViGEmBus.
    // El modo teclado no usa nada de esta clase.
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
        }

        // Acomodo que Clone Hero (v1.1) asigna por defecto a un mando de Xbox,
        // así no hay que configurar nada para la guitarra
        public void Enviar(Estado e)
        {
            if (!conectado) return;
            pad.SetSliderValue(Xbox360Slider.LeftTrigger, (byte)(e.Verde ? 255 : 0));
            pad.SetButtonState(Xbox360Button.LeftShoulder, e.Rojo);
            pad.SetButtonState(Xbox360Button.RightShoulder, e.Amarillo);
            pad.SetSliderValue(Xbox360Slider.RightTrigger, (byte)(e.Azul ? 255 : 0));
            pad.SetButtonState(Xbox360Button.A, e.Naranja);
            pad.SetButtonState(Xbox360Button.X, e.Pedal);
            pad.SetButtonState(Xbox360Button.Up, e.Arriba || e.StickY > 50);
            pad.SetButtonState(Xbox360Button.Down, e.Abajo || e.StickY < 14);
            pad.SetButtonState(Xbox360Button.Left, e.StickX < 14);
            pad.SetButtonState(Xbox360Button.Right, e.StickX > 50);
            pad.SetButtonState(Xbox360Button.Start, e.Mas);
            pad.SetButtonState(Xbox360Button.Back, e.Menos || e.Inclinada);
            pad.SetAxisValue(Xbox360Axis.LeftThumbX, (short)(e.Whammy * 32767 / 100));
            pad.SubmitReport();
        }

        public void Dispose()
        {
            try { Activar(false); } catch (Exception) { }
            cliente.Dispose();
        }
    }
}
