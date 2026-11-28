<p align="center"><img src="docs/icono.png" width="128" alt="Icono de WiiGuitar LAGG"></p>

<h1 align="center">WiiGuitar LAGG</h1>

<p align="center">Guitarra y batería de Wii en la PC con Clone Hero, hasta 4 jugadores y sin escribir ningún PIN.</p>

<p align="center"><a href="https://github.com/LuisAldrichGuz/WiiGuitarLAGG/releases/latest"><b>⬇ Descargar para Windows</b></a></p>

<p align="center"><img src="docs/tocando.gif" width="720" alt="La guitarra en vivo: notas, rasgueo, whammy y Star Power"></p>

<sub>Las imágenes y animaciones se generan con el modo demostración de la app.</sub>

## Cómo enlazar

<p align="center"><img src="docs/enlazar.gif" width="560" alt="Pasos: conectar el instrumento, pulsar Enlazar, presionar el botón rojo y listo"></p>

1. Conecta la guitarra o la batería al control de Wii.
2. Abre WiiGuitar LAGG, ve a **Conexión** y pulsa **Enlazar control**.
3. Presiona el **botón rojo** junto a las pilas (también sirve **1 + 2**).
4. Listo: la primera luz del control se queda fija y la consola dice qué instrumento detectó.

Para otro jugador, pulsa **Enlazar otro** y repite. Los controles ya enlazados se conectan solos. Si algo se atora, usa **Borrar enlaces guardados** y vuelve a empezar.

## Descargas

| Qué | Para qué | Enlace |
|---|---|---|
| **WiiGuitar LAGG** | La app | [Última versión](https://github.com/LuisAldrichGuz/WiiGuitarLAGG/releases/latest) |
| **Clone Hero** | El juego | [clonehero.net](https://clonehero.net) |
| **ViGEmBus** (controlador) | Solo para **mandos virtuales**: jugadores 2 a 4, o «Todos Xbox» | [Descargar ViGEmBus](https://github.com/nefarius/ViGEmBus/releases/latest) |

Para un jugador en modo teclado **no hace falta instalar ningún controlador**. El Bluetooth usa el de Windows y la app usa el .NET Framework que ya viene incluido. La pestaña **Ajustes** tiene estos enlaces y te dice si ViGEmBus ya está instalado.

## Necesitas

- Windows 10 u 11 de 64 bits con Bluetooth.
- Un control de Wii (Wii Remote) por jugador, con una guitarra de Wii o la batería de Guitar Hero World Tour.

## Instalación

1. Descarga el `.zip` de [Releases](https://github.com/LuisAldrichGuz/WiiGuitarLAGG/releases/latest).
2. Antes de descomprimir: clic derecho en el zip → **Propiedades** → **Desbloquear** (necesario para los mandos virtuales).
3. Descomprime y abre `WiiGuitarLAGG.exe`. Cierra antes cualquier versión anterior.

La app no está firmada digitalmente, así que Windows puede mostrar una advertencia la primera vez. Si prefieres, [compílala tú](#compilar).

## Cómo jugar

1. Enlaza tus controles. El primero es el **jugador 1**; con **Mover a** puedes cambiar los lugares.
2. Abre Clone Hero. En cada instrumento presiona **+** y elige un perfil con **verde**.
3. Haz clic en la ventana del juego y a tocar.

Clone Hero solo permite el teclado al jugador 1, por eso los jugadores 2 a 4 usan un mando virtual. Con mando, deja apagado el **Gamepad Mode** del perfil para tocar la guitarra con rasgueo.

## La app

| Pestaña | Qué hay |
|---|---|
| **Tocar** | Los 4 jugadores, el instrumento en vivo y vibrar, calibrar, apagar o mover de lugar |
| **Conexión** | Enlazar, la animación de los pasos, tus controles y la consola |
| **Teclas** | Cambiar las teclas del jugador 1 |
| **Ajustes** | Salida al juego, Star Power, ahorro de pila, ventana y descargas |

La ventana se puede cambiar de tamaño. Si Windows tiene las animaciones desactivadas, la app tampoco las usa.

![Tocar](docs/capturas/tocando.png)

![Conexión](docs/capturas/conexion.png)

![Batería](docs/capturas/bateria.png)

![Ajustes](docs/capturas/ajustes.png)

![Teclas](docs/capturas/teclas.png)

## Botones

| Guitarra / batería | Teclado (J1) | Mando «Clone Hero» | Mando «estándar» |
|---|---|---|---|
| Verde | A | LT | A |
| Rojo | S | LB | B |
| Amarillo | J | RB | Y |
| Azul | K | RT | X |
| Naranja | L | A | LB (batería: RB) |
| Pedal de batería | Espacio | X | LB |
| Rasgueo arriba / abajo | ↑ / ↓ | Cruceta ↑ / ↓ | Cruceta ↑ / ↓ |
| + | Enter | Start | Start |
| − | H | Back | Back |
| Inclinar la guitarra | H | Stick derecho Y y Back | Stick derecho Y y Back |
| Whammy | ; | Stick izquierdo X | Stick derecho X |
| Joystick izquierda / derecha | ← / → | Cruceta | Cruceta |

- **Mando «Clone Hero»** (predeterminado): el acomodo que Clone Hero 1.1 asigna solo a un mando de Xbox.
- **Mando «estándar»**: el de los instrumentos de Xbox 360, para otros juegos o para asignarlo a mano.
- Para la **batería** hay que asignar los parches en el juego (controles → perfil de batería de 5 carriles).
- **Star Power** solo se activa con la barra del juego a la mitad o más. Al levantar el mástil la app da un toque; baja la guitarra para volver a activarlo. Apágalo mientras asignas botones a mano.
- La tecla del whammy se ajusta a la distribución de tu teclado.
- Las teclas solo se envían con **Clone Hero** o **YARG** al frente, así no se escribe en otras ventanas.

## Apagar y ahorrar pila

Botón de encendido arriba a la derecha, menú de la bandeja, mantener **+ y −** 2 segundos o ejecutar `WiiGuitarLAGG.exe --apagar` (sirve para un acceso directo). También se apaga solo tras 5, 10 o 15 minutos sin uso y al cerrar la app, salvo que elijas «Nunca».

## Problemas comunes

| Pasa esto | Haz esto |
|---|---|
| No aparece el control | Cambia las pilas, usa **Borrar enlaces guardados**, luego **Enlazar control** y presiona el botón rojo. |
| «Sin instrumento» | Desconecta y vuelve a conectar firme el cable al control. |
| Se mueve solo o el whammy queda activo | Suelta todo y pulsa **Calibrar**. |
| El juego no responde | Haz clic en la ventana del juego. Revisa que sus teclas sean las de la tabla. |
| Entradas dobles | Cierra WiitarThing u otros programas parecidos, y Steam si usas mandos virtuales. |
| No se crea el mando virtual | Instala [ViGEmBus](https://github.com/nefarius/ViGEmBus/releases/latest) y desbloquea el zip antes de descomprimir. |

El registro y los ajustes están en `%APPDATA%\WiiGuitarLAGG`.

## Estado de la versión 1.2

Probado con un control y una guitarra reales en Windows 11: enlace desde cero y detección de la guitarra (1.1); trastes, rasgueo, lectura del whammy, + y − (1.0). Los botones del mando virtual se comprobaron de forma automática en Windows.

**Aún sin confirmar:** el arreglo del whammy y el Star Power por inclinación dentro del juego, la interfaz nueva con instrumentos conectados, varios controles a la vez, la batería (programada según la documentación de WiiBrew) y el apagado automático. Si algo falla, abre un [issue](https://github.com/LuisAldrichGuz/WiiGuitarLAGG/issues).

## Compilar

No necesitas instalar Visual Studio: usa el compilador de .NET Framework incluido en Windows.

```powershell
powershell -ExecutionPolicy Bypass -File compilar.ps1
```

La primera vez descarga [Nefarius.ViGEm.Client](https://www.nuget.org/packages/Nefarius.ViGEm.Client/) desde nuget.org. El resultado queda en `bin\`. El icono se regenera con `herramientas\crear_icono.ps1` y los GIF con `herramientas\crear_gifs.ps1` (necesita [ffmpeg](https://ffmpeg.org/download.html)).

## Cómo funciona

| Paso | Detalle |
|---|---|
| Enlace | Busca `Nintendo RVL-CNT-01`, lo autentica con los 6 bytes de la dirección Bluetooth de la PC (botón rojo) o del control (1 + 2) y activa su servicio HID. |
| Activar el instrumento | Escribe `0x55` en el registro `0xA400F0` y `0x00` en `0xA400FB`. |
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
| `src/Ventana.cs`, `src/Paginas.cs`, `src/Piezas.cs` | Ventana, pestañas y controles |
| `src/Dibujo.cs`, `src/Efectos.cs`, `src/Animador.cs` | Instrumentos en vivo y animaciones |
| `src/Guia.cs`, `src/Animaciones.cs` | Animación de enlace y GIF |
| `src/Tema.cs`, `src/Descargas.cs` | Estilo visual y enlaces |

## Créditos

- Documentación del protocolo: la comunidad de [WiiBrew](https://wiibrew.org/wiki/Wiimote).
- El método de enlace sigue el de [WiitarThing](https://github.com/TheNathannator/WiitarThing).
- [ViGEm.NET](https://github.com/nefarius/ViGEm.NET) y ViGEmBus, de Nefarius y colaboradores. Ver [avisos de terceros](AVISOS-TERCEROS.md).

Proyecto independiente, sin relación con Nintendo, Activision ni Clone Hero. Los nombres y marcas pertenecen a sus dueños.

## Estilo

Sigue el estilo de [luisaldrichguz.net](https://luisaldrichguz.net): rojo carmín sobre negro, esquinas cortadas, paralelogramos y sombras duras. Los títulos usan la fuente Symtext, de Neale Davidson, que **no se distribuye** aquí: si la tienes con su licencia, ponla en `fuentes\Symtext.ttf` junto al programa; si no, se usa Segoe UI. Las capturas muestran la app con Symtext.

## Licencia

[MIT](LICENSE). El logo LAG (`assets/logo-lag.png`) es la marca del autor y no está cubierto por esta licencia.
