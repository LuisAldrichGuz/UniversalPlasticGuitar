using System;
using Nefarius.ViGEm.Client;
using Nefarius.ViGEm.Client.Targets;
using Nefarius.ViGEm.Client.Targets.Xbox360;

namespace WiiGuitarLAGG
{
    // Salida opcional como mando Xbox 360 virtual. Requiere el controlador ViGEmBus.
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

        static short Eje(int v)
        {
            int r = (v - 32) * 32767 / 28;
            if (Math.Abs(v - 32) <= 4) r = 0;
            return (short)Math.Max(-32768, Math.Min(32767, r));
        }

        // Acomodo estándar de las guitarras de Xbox 360
        public void Enviar(Estado e)
        {
            if (!conectado) return;
            pad.SetButtonState(Xbox360Button.A, e.Verde);
            pad.SetButtonState(Xbox360Button.B, e.Rojo);
            pad.SetButtonState(Xbox360Button.Y, e.Amarillo);
            pad.SetButtonState(Xbox360Button.X, e.Azul);
            pad.SetButtonState(Xbox360Button.LeftShoulder, e.Naranja);
            pad.SetButtonState(Xbox360Button.Up, e.Arriba);
            pad.SetButtonState(Xbox360Button.Down, e.Abajo);
            pad.SetButtonState(Xbox360Button.Start, e.Mas);
            pad.SetButtonState(Xbox360Button.Back, e.Menos || e.Inclinada);
            pad.SetAxisValue(Xbox360Axis.LeftThumbX, Eje(e.StickX));
            pad.SetAxisValue(Xbox360Axis.LeftThumbY, Eje(e.StickY));
            pad.SetAxisValue(Xbox360Axis.RightThumbX, (short)(-32768 + e.Whammy * 65535 / 100));
            pad.SubmitReport();
        }

        public void Dispose()
        {
            try { Activar(false); } catch (Exception) { }
            cliente.Dispose();
        }
    }
}
