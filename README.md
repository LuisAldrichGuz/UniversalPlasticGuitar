<p align="center"><img src="docs/icono.png" width="128" alt="Icono de WiiGuitar LAGG"></p>

<h1 align="center">WiiGuitar LAGG</h1>

<p align="center">Guitarra y batería de Wii en la PC con Clone Hero, hasta 4 jugadores y sin PIN.</p>

<p align="center"><a href="https://github.com/LuisAldrichGuz/WiiGuitarLAGG/releases/latest"><b>⬇ Descargar para Windows</b></a></p>

![WiiGuitar LAGG tocando](docs/capturas/tocando.png)

<sub>Las capturas se generan con el modo demostración de la app (`--capturas`).</sub>

## Qué hace

- **Enlaza el control de Wii con un botón:** el PIN se calcula solo. **Restablecer** borra los enlaces guardados para empezar de cero.
- **Hasta 4 jugadores**, cada uno con su control, su pestaña y su luz de jugador.
- **Guitarra y batería en vivo:** trastes, rasgueo, parches, platillos, pedal, + y −, whammy, joystick y pila.
- **Teclado para el jugador 1** (predeterminado): usa las teclas que Clone Hero ya trae asignadas. No necesita controladores.
- **Mandos Xbox virtuales** para los jugadores 2 a 4 (o para todos) mediante [ViGEmBus](https://github.com/nefarius/ViGEmBus/releases).
- Teclas configurables, Star Power al inclinar, calibración, vibración, luz de jugador 1 a 4, minimizar a la bandeja y ajustes guardados.
- **Apagado rápido:** botón de encendido arriba, menú de la bandeja, mantener **+ y −** 2 segundos o ejecutar `WiiGuitarLAGG.exe --apagar` (sirve para un acceso directo).
- **Ahorro de pila:** botón **Apagar** y apagado automático tras 5, 10 o 15 minutos sin uso (también se apaga al cerrar la app, salvo que elijas «Nunca»).
- Solo envía teclas cuando **Clone Hero** o **YARG** están al frente, así no escribe en otras ventanas.

## Necesitas

- Windows 10 u 11 de 64 bits con Bluetooth.
- Un control de Wii (Wii Remote) por jugador, con una guitarra de Wii o la batería de Guitar Hero World Tour conectada.
- Para 2 jugadores o más: [ViGEmBus](https://github.com/nefarius/ViGEmBus/releases).

## Instalación

1. Descarga el `.zip` de [Releases](https://github.com/LuisAldrichGuz/WiiGuitarLAGG/releases/latest).
2. Antes de descomprimir: clic derecho en el zip → **Propiedades** → **Desbloquear** (necesario para los mandos virtuales).
3. Descomprime y abre `WiiGuitarLAGG.exe`.

La app no está firmada digitalmente, así que Windows puede mostrar una advertencia la primera vez. Si prefieres, [compílala tú](#compilar).

## Cómo jugar

1. Conecta cada instrumento a su control.
2. Abre WiiGuitar LAGG y pulsa **Enlazar control**; luego presiona el **botón rojo** junto a las pilas (o **1 + 2**). Para otro jugador, pulsa **Enlazar otro control** y repite. Los ya enlazados se conectan solos.
3. El primer control es el **jugador 1**. Con **Mover a** puedes cambiar los lugares.
4. Abre Clone Hero. En cada instrumento presiona **+** y elige un perfil con **verde**.
5. Opcional: activa **Star Power al inclinar** cuando ya hayas entrado al juego.

Clone Hero solo permite el teclado al jugador 1, por eso los jugadores 2 a 4 usan un mando virtual. Si usas mando, deja apagado el **Gamepad Mode** del perfil para tocar la guitarra con rasgueo.

| Guitarra / batería | Jugador 1 (teclado) | Mando virtual |
|---|---|---|
| Verde | A | LT |
| Rojo | S | LB |
| Amarillo | J | RB |
| Azul | K | RT |
| Naranja | L | A |
| Pedal de batería | Espacio | X |
| Rasgueo arriba / abajo | ↑ / ↓ | Cruceta ↑ / ↓ |
| + | Enter | Start |
| − o inclinar | H | Back |
| Whammy | ; (Ñ en teclado latino) | Stick izquierdo X |
| Joystick | ← / → | Cruceta |

Las asignaciones de guitarra son las que Clone Hero 1.1 trae por defecto. Para la **batería** hay que asignar los parches en el juego (controles → perfil de batería de 5 carriles).

![Batería](docs/capturas/bateria.png)

![Cambiar teclas](docs/capturas/teclas.png)

![Star Power](docs/capturas/star-power.png)

## Problemas comunes

| Pasa esto | Haz esto |
|---|---|
| No aparece el control | Cambia las pilas, pulsa **Restablecer**, luego **Enlazar control** y presiona el botón rojo. |
| «Sin guitarra» | Desconecta y vuelve a conectar firme el cable al control. |
| Se mueve solo o el whammy queda activo | Suelta todo y pulsa **Calibrar**. |
| El juego no responde | Haz clic en la ventana del juego. Revisa que sus teclas sean las de la tabla. |
| Entradas dobles | Cierra WiitarThing u otros programas parecidos, y Steam si usas mandos virtuales. |
| No se crea el mando virtual | Instala ViGEmBus y desbloquea el zip antes de descomprimir. |

El registro y los ajustes están en `%APPDATA%\WiiGuitarLAGG`.

## Estado de la versión 1.1

Probado con un control y una guitarra reales en Windows 11: enlace desde cero y detección de la guitarra (1.1); trastes, rasgueo, whammy, + y − (1.0).

**Aún sin confirmar:** varios controles a la vez, la batería (programada según la documentación de WiiBrew), las teclas y los mandos virtuales dentro del juego, Star Power por inclinación y el apagado automático. Si algo falla, abre un [issue](https://github.com/LuisAldrichGuz/WiiGuitarLAGG/issues).

## Compilar

No necesitas instalar Visual Studio: usa el compilador de .NET Framework incluido en Windows.

```powershell
powershell -ExecutionPolicy Bypass -File compilar.ps1
```

La primera vez descarga [Nefarius.ViGEm.Client](https://www.nuget.org/packages/Nefarius.ViGEm.Client/) desde nuget.org. El resultado queda en `bin\`. El icono se regenera con `herramientas\crear_icono.ps1`.

## Cómo funciona

| Paso | Detalle |
|---|---|
| Enlace | Busca `Nintendo RVL-CNT-01`, lo autentica con los 6 bytes de la dirección Bluetooth de la PC (botón rojo) o del control (1 + 2) y activa su servicio HID. |
| Activar la guitarra | Escribe `0x55` en el registro `0xA400F0` y `0x00` en `0xA400FB`. |
| Lectura | Reporte `0x35` continuo: botones, acelerómetro y 16 bytes de extensión. |
| Guitarra | Joystick, barra táctil, whammy y dos bytes de botones (0 = presionado). |
| Tipo | El identificador en `0xA400FA` distingue guitarra (`00`) y batería (`01`). Si el control no contesta, se deduce por la forma de los datos. |
| Detalle | En la guitarra probada, + y − llegan como botones del control; se leen ambas formas. |

| Archivo | Contenido |
|---|---|
| `src/Bluetooth.cs` | Enlace, apagado y borrado de enlaces |
| `src/Hid.cs` | Búsqueda del control |
| `src/Gestor.cs` | Reparte hasta 4 controles |
| `src/Dispositivo.cs` | Protocolo del control, la guitarra y la batería |
| `src/Teclado.cs`, `src/MandoXbox.cs` | Salidas al juego |
| `src/Ventana.cs`, `src/Dibujo.cs` | Interfaz |

## Créditos

- Documentación del protocolo: la comunidad de [WiiBrew](https://wiibrew.org/wiki/Wiimote).
- El método de enlace sigue el de [WiitarThing](https://github.com/TheNathannator/WiitarThing).
- [ViGEm.NET](https://github.com/nefarius/ViGEm.NET) y ViGEmBus, de Nefarius y colaboradores. Ver [avisos de terceros](AVISOS-TERCEROS.md).

Proyecto independiente, sin relación con Nintendo, Activision ni Clone Hero. Los nombres y marcas pertenecen a sus dueños.

## Licencia

[MIT](LICENSE)
