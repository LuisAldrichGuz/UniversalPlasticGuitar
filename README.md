<p align="center"><img src="docs/icono.png" width="128" alt="Icono de WiiGuitar LAGG"></p>

<h1 align="center">WiiGuitar LAGG</h1>

<p align="center">Usa tu guitarra de Wii en la PC con Clone Hero. Sin PIN y sin remapear.</p>

<p align="center"><a href="https://github.com/LuisAldrichGuz/WiiGuitarLAGG/releases/latest"><b>⬇ Descargar para Windows</b></a></p>

![WiiGuitar LAGG tocando](docs/capturas/tocando.png)

<sub>Las capturas se generan con el modo demostración de la app (`--capturas`).</sub>

## Qué hace

- **Enlaza el control de Wii sin PIN** con un botón.
- **Guitarra en vivo:** trastes, rasgueo, + y −, whammy, joystick y pila.
- **Modo teclado** (predeterminado): usa las teclas que Clone Hero ya trae asignadas. No necesita controladores.
- **Modo mando Xbox** (opcional) mediante [ViGEmBus](https://github.com/nefarius/ViGEmBus/releases).
- Teclas configurables, Star Power al inclinar, calibración, vibración, luz de jugador 1 a 4, minimizar a la bandeja y ajustes guardados.
- Solo envía teclas cuando **Clone Hero** o **YARG** están al frente, así no escribe en otras ventanas.

## Necesitas

- Windows 10 u 11 de 64 bits con Bluetooth.
- Un control de Wii (Wii Remote) y una guitarra de Wii conectada a él.

## Instalación

1. Descarga el `.zip` de [Releases](https://github.com/LuisAldrichGuz/WiiGuitarLAGG/releases/latest).
2. Antes de descomprimir: clic derecho en el zip → **Propiedades** → **Desbloquear** (necesario para el modo mando Xbox).
3. Descomprime y abre `WiiGuitarLAGG.exe`.

La app no está firmada digitalmente, así que Windows puede mostrar una advertencia la primera vez. Si prefieres, [compílala tú](#compilar).

## Cómo jugar

1. Conecta la guitarra al control.
2. Abre WiiGuitar LAGG y pulsa **Enlazar control**; luego presiona el **botón rojo** junto a las pilas (o **1 + 2**). Si ya estaba enlazado, se conecta solo.
3. Abre Clone Hero, presiona **+** y elige tu perfil con **verde**. Juegas con el teclado.
4. Opcional: activa **Star Power al inclinar** cuando ya hayas entrado al juego.

| Guitarra | Tecla | En modo mando Xbox |
|---|---|---|
| Verde | A | A |
| Rojo | S | B |
| Amarillo | J | Y |
| Azul | K | X |
| Naranja | L | LB |
| Rasgueo arriba / abajo | ↑ / ↓ | Cruceta ↑ / ↓ |
| + | Enter | Start |
| − o inclinar | H | Back |
| Whammy | ; (Ñ en teclado latino) | Stick derecho X |
| Joystick izquierda / derecha | ← / → | Stick izquierdo |

En modo mando Xbox tienes que asignar los botones dentro del juego.

![Cambiar teclas](docs/capturas/teclas.png)

![Star Power](docs/capturas/star-power.png)

## Problemas comunes

| Pasa esto | Haz esto |
|---|---|
| No aparece el control | Cambia las pilas, pulsa **Enlazar control** y repite el botón rojo mientras busca. |
| «Sin guitarra» | Desconecta y vuelve a conectar firme el cable al control. |
| Se mueve solo o el whammy queda activo | Suelta todo y pulsa **Calibrar**. |
| El juego no responde | Haz clic en la ventana del juego. Revisa que sus teclas sean las de la tabla. |
| Entradas dobles | Cierra WiitarThing u otros programas parecidos, y Steam si usas el modo mando. |
| El modo mando Xbox falla | Instala ViGEmBus y desbloquea el zip antes de descomprimir. |

El registro y los ajustes están en `%APPDATA%\WiiGuitarLAGG`.

## Estado de la versión 1.0

Probado con una guitarra real en Windows 11: conexión, detección de la guitarra, pila, trastes, rasgueo, whammy y + / −.

Aún sin confirmar: el botón **Enlazar control** en un enlace desde cero, Star Power por inclinación, vibración, calibración, luz de jugador y el modo mando Xbox en la versión actual. Se maneja **una guitarra a la vez**. Si algo falla, abre un [issue](https://github.com/LuisAldrichGuz/WiiGuitarLAGG/issues).

## Compilar

No necesitas instalar Visual Studio: usa el compilador de .NET Framework incluido en Windows.

```powershell
powershell -ExecutionPolicy Bypass -File compilar.ps1
```

La primera vez descarga [Nefarius.ViGEm.Client](https://www.nuget.org/packages/Nefarius.ViGEm.Client/) desde nuget.org. El resultado queda en `bin\`. El icono se regenera con `herramientas\crear_icono.ps1`.

## Cómo funciona

| Paso | Detalle |
|---|---|
| Enlace | Busca `Nintendo RVL-CNT-01` y activa su servicio HID, sin autenticación. |
| Activar la guitarra | Escribe `0x55` en el registro `0xA400F0` y `0x00` en `0xA400FB`. |
| Lectura | Reporte `0x35` continuo: botones, acelerómetro y 16 bytes de extensión. |
| Guitarra | Joystick, barra táctil, whammy y dos bytes de botones (0 = presionado). |
| Detalle | En la guitarra probada, + y − llegan como botones del control; se leen ambas formas. |

| Archivo | Contenido |
|---|---|
| `src/Bluetooth.cs` | Enlace sin PIN |
| `src/Hid.cs` | Búsqueda del control |
| `src/Puente.cs` | Protocolo del control y la guitarra |
| `src/Teclado.cs`, `src/MandoXbox.cs` | Salidas al juego |
| `src/Ventana.cs`, `src/Dibujo.cs` | Interfaz |

## Créditos

- Documentación del protocolo: la comunidad de [WiiBrew](https://wiibrew.org/wiki/Wiimote).
- [ViGEm.NET](https://github.com/nefarius/ViGEm.NET) y ViGEmBus, de Nefarius y colaboradores. Ver [avisos de terceros](AVISOS-TERCEROS.md).

Proyecto independiente, sin relación con Nintendo, Activision ni Clone Hero. Los nombres y marcas pertenecen a sus dueños.

## Licencia

[MIT](LICENSE)
