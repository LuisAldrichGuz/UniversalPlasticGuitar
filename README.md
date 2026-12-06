<p align="center"><img src="docs/icono.png" width="128" alt="Icono de Universal Plastic Guitar"></p>

<h1 align="center">Universal Plastic Guitar</h1>

<p align="center">Guitarras y baterías de plástico de Wii, PlayStation y Xbox en la PC, para Clone Hero y YARG, hasta 4 jugadores.<br>Los drivers vienen incluidos en la descarga. En español e inglés.</p>

<p align="center"><a href="https://github.com/LuisAldrichGuz/UniversalPlasticGuitar/releases/latest"><b>⬇ Descargar para Windows</b></a> · <a href="docs/demo.mp4">Video (35 s)</a> · <a href="docs/demo-en.mp4">Video in English</a></p>

<p align="center"><img src="docs/tocando.gif" width="720" alt="La guitarra en vivo: notas, rasgueo, whammy y Star Power"></p>

<sub>Las imágenes y animaciones se generan con el modo demostración de la app. Antes se llamaba WiiGuitar LAGG.</sub>

## Instalación

1. Descarga `UniversalPlasticGuitar-2.0-Instalar.exe` de [Releases](https://github.com/LuisAldrichGuz/UniversalPlasticGuitar/releases/latest).
2. Ábrelo y pulsa **Instalar**. No pide permisos de administrador y trae los instaladores de los drivers.
3. Si abajo a la izquierda aparece el botón rojo **⚠ Driver**, púlsalo y acepta el permiso de Windows.

¿Sin instalar nada? Descarga el `.zip`, clic derecho → **Propiedades** → **Desbloquear**, descomprime todo (deja la carpeta `drivers` junto al programa) y abre `UniversalPlasticGuitar.exe`.

Ni la app ni el instalador están firmados digitalmente todavía, así que Windows puede mostrar una advertencia la primera vez. Si prefieres, [compílala tú](#compilar). Necesitas Windows 10 u 11 de 64 bits; los controles de Wii necesitan Bluetooth. La app se desinstala desde **Configuración → Aplicaciones**.

## Drivers

![Drivers](docs/capturas/drivers.png)

| Qué | Para qué | ¿Viene en la descarga? |
|---|---|---|
| [ViGEmBus 1.22.0](https://github.com/nefarius/ViGEmBus) | Mandos virtuales: jugadores 2 a 4, «Todos Xbox» y YARG | Sí, botón **Instalar** |
| [RB4InstrumentMapper 5.3.0](https://github.com/TheNathannator/RB4InstrumentMapper) | Solo instrumentos de Xbox One (necesitan además su receptor de Xbox) | Sí, botón **Instalar** |
| Bluetooth, controladores USB y de Xbox 360, .NET Framework | Todo lo demás | Ya los trae Windows |

Son los instaladores oficiales, sin cambios; la app comprueba su huella SHA-256 antes de abrirlos. Para un solo jugador en modo teclado no hace falta instalar nada. Los juegos no vienen incluidos: [Clone Hero](https://clonehero.net) y [YARG](https://yarg.in).

## Conectar un instrumento

La pantalla principal muestra tus **4 jugadores**. Pulsa **+** en un puesto libre, elige tu consola (cada una muestra los juegos que tienen instrumentos para ella) y sigue los pasos animados de uno en uno. Casi todo son iconos: **deja el ratón encima** para ver qué hace cada uno.

![Los 4 jugadores](docs/capturas/cuadricula.png)

![Inicio sin instrumentos](docs/capturas/inicio.png)

<p align="center"><img src="docs/consolas.gif" width="760" alt="Animaciones para conectar instrumentos de Wii, PlayStation, Xbox 360 y Xbox One"></p>

### Control de Wii

<p align="center"><img src="docs/enlazar.gif" width="560" alt="Pasos: conectar el instrumento, pulsar Enlazar, presionar el botón rojo y listo"></p>

1. Conecta la guitarra o la batería al control de Wii.
2. En un puesto libre pulsa **+ → Wii** y avanza hasta **Enlazar**.
3. Presiona el **botón rojo** junto a las pilas (también sirve **1 + 2**).
4. Listo: la primera luz del control se queda fija y la app dice qué instrumento detectó.

Para otro jugador, usa otro puesto libre y repite. Los ya enlazados se conectan solos. Si algo se atora, borra los enlaces (el **bote de basura**) y vuelve a empezar. Los instrumentos USB y de Xbox 360 aparecen solos al conectarlos.

![Agregar](docs/capturas/agregar.png)

![Conectar un control de Wii](docs/capturas/conexion.png)

![Conectado](docs/capturas/listo.png)

Cada consola tiene sus pasos animados:

| PlayStation | Xbox 360 | Xbox One |
|---|---|---|
| ![Pasos de PlayStation](docs/capturas/agregar-playstation.png) | ![Pasos de Xbox 360](docs/capturas/agregar-xbox360.png) | ![Pasos de Xbox One](docs/capturas/agregar-xboxone.png) |

## Probar, jugar y reportar

- **Probar:** cada botón se enciende al presionarlo, para ver al momento si alguno no jala.
- **Jugar:** revisa instrumento, driver y juego, y abre Clone Hero o YARG.
- **Reportar** (la banderita): arma un reporte con el modelo, la prueba y el registro. Lo revisas y tú decides si lo envías como issue en GitHub; antes se le quitan direcciones Bluetooth, correos y tu nombre de usuario.

![Probar](docs/capturas/probar.png)

![Jugar](docs/capturas/jugar.png)

![Reporte](docs/capturas/reporte.png)

## Compatibilidad

| Instrumento | Cómo se conecta | Qué hace la app | Estado |
|---|---|---|---|
| Guitarra de Wii (Wii Remote) | Bluetooth | La pasa a teclado o mando virtual | **Probada con hardware** |
| Batería de Wii (Guitar Hero World Tour) | Bluetooth | La pasa a teclado o mando virtual | **Probada con hardware** ([se asigna una vez](#batería-en-clone-hero)) |
| Guitar Hero Live PS3 / Wii U | Su receptor USB | La reconoce y le manda el «latido» que necesita | Sin probar |
| Guitar Hero Live PS4 | Su receptor USB | La reconoce y le manda el «latido» que necesita | Sin probar |
| Guitar Hero Live Xbox 360 | Su receptor USB | La reconoce (Windows la ve como mando) | Sin probar |
| Guitarras y baterías Guitar Hero / Rock Band de Xbox 360 | Cable o receptor | Las reconoce | Sin probar |
| Guitarras y baterías Guitar Hero / Rock Band de PS3, y de Rock Band para Wii con receptor | USB | Las reconoce | Sin probar |
| Guitarras Rock Band 4 de PS4 y PS5 (Riffmaster, CRKD) y baterías RB4 de PS4 | Cable o receptor USB (no Bluetooth) | Las reconoce | Sin probar |
| Santroller de 6 trastes | USB | La reconoce | Sin probar |
| Instrumentos de **Xbox One**, incluida la Guitar Hero Live | Receptor de Xbox | Los lee RB4InstrumentMapper (incluido) | Sin probar |
| Guitar Hero Live de iPhone | Bluetooth | Usa [GHLtarUtility](https://github.com/ghlre/GHLtarUtility) (no incluido) | No lo lee la app |

«Sin probar» significa programado según la documentación de la comunidad ([PlasticBand](https://github.com/TheNathannator/PlasticBand)) y comprobado con datos de ejemplo, pero no con el aparato. Si tienes uno, cuéntanos en un [issue](https://github.com/LuisAldrichGuz/UniversalPlasticGuitar/issues).

**Instrumentos USB y Xbox 360:** por defecto la app solo los muestra (y mantiene vivas las Live), porque el juego ya los lee. Si tu juego no los reconoce, activa **Ajustes → Convertir USB / Xbox** y quita el original en el juego para no duplicar pulsaciones.

![Guitarra Live](docs/capturas/live.png)

## Cómo jugar

1. Enlaza o conecta tus instrumentos. El primero es el **jugador 1**; en la vista grande, los números junto a **⇄** cambian los lugares.
2. Abre Clone Hero. En cada instrumento presiona **+** y elige un perfil con **verde**.
3. Haz clic en la ventana del juego y a tocar.

Clone Hero solo permite el teclado al jugador 1, por eso los jugadores 2 a 4 usan un mando virtual. Con mando, deja apagado el **Gamepad Mode** del perfil para tocar la guitarra con rasgueo.

## Batería en Clone Hero

![Batería](docs/capturas/bateria.png)

Clone Hero solo asigna guitarras por su cuenta; la batería se configura **una vez**:

1. La batería debe salir como mando: ya es así si no es el jugador 1; si lo es, usa **Ajustes → Salida → Todos**. Deja el mando en **Clone Hero**.
2. En el juego presiona **+** en la batería y en su perfil pon **Controller: 5 Lane Drums**.
3. En el menú principal pulsa **Espacio** y, en la columna de mando de ese jugador, borra lo asignado a los parches.
4. Asigna cada fila golpeando su parche:

| Fila en Clone Hero | Golpea |
|---|---|
| Red | Parche rojo |
| Blue | Parche azul |
| Green | Parche verde |
| Yellow Cymbal | Platillo amarillo |
| Green Cymbal | Platillo naranja |
| Orange | Pedal |

Deja **Yellow**, **Blue Cymbal** y **Open** sin asignar. El joystick de la batería mueve los menús. Guía oficial: [Drum Mapping Guide](https://wiki.clonehero.net/books/guitars-drums-controllers/page/drum-mapping-guide).

## YARG

[YARG](https://yarg.in) lee por su cuenta muchos instrumentos de PlayStation y Xbox: con ellos deja **Convertir** apagado. Según su wiki, todavía no tiene modo de 6 trastes: la Live se asigna como guitarra de 5.

Para la guitarra de Wii, que se asigna a mano:

1. En la app: **Ajustes → Salida → Todos** y mando **Estándar**.
2. En YARG: **Profiles → Add Profile → Connect → Add Device** y elige el mando de Xbox.
3. Usa el modo **Five Fret Guitar or Bass** y en las asignaciones pon los trastes, el rasgueo, Star Power y Whammy.

Esto sigue la [wiki de YARG](https://wiki.yarg.in/wiki/Profiles) y aún no se ha probado dentro del juego. Si YARG se cierra al usar una guitarra virtual, revisa su [solución de problemas](https://wiki.yarg.in/wiki/Help:Troubleshooting/Instruments).

## La app

| Sección | Qué hay |
|---|---|
| **Instrumentos** | Los 4 jugadores a la vez (**+** para agregar) y la vista grande: el instrumento en vivo, que se inclina con tu guitarra, y vibrar, calibrar, apagar o mover de lugar |
| **Probar** | La prueba de botones y el reporte |
| **Jugar** | La lista de «todo listo» y abrir el juego |
| **Drivers** | Instalar lo necesario y descargar los juegos |
| **Teclas** | Cambiar las teclas del jugador 1 |
| **Ajustes** | Salida al juego, Star Power, ahorro de pila, avisos de versión e idioma |

La ventana se puede cambiar de tamaño. Si Windows tiene las animaciones desactivadas, la app tampoco las usa. Al abrir, pregunta a GitHub si hay una versión nueva y te avisa; no envía datos tuyos y se apaga en **Ajustes**.

![Instrumentos](docs/capturas/tocando.png)

![Star Power al levantar la guitarra](docs/capturas/star-power.png)

![Ajustes](docs/capturas/ajustes.png)

![Teclas](docs/capturas/teclas.png)

## Botones

| Guitarra / batería | Teclado (J1) | Mando «Clone Hero» | Mando «estándar» |
|---|---|---|---|
| Verde | A | LT | A |
| Rojo | S | LB | B |
| Amarillo | J | RB | Y |
| Azul | K | RT | X |
| Naranja | L | A (batería: X) | LB (batería: RB) |
| Pedal de batería | Espacio | A | LB |
| Rasgueo arriba / abajo | ↑ / ↓ | Cruceta ↑ / ↓ | Cruceta ↑ / ↓ |
| + | Enter | Start | Start |
| − | H | Back | Back |
| Inclinar la guitarra | H | Stick derecho Y y Back | Stick derecho Y y Back |
| Whammy | ; | Stick izquierdo X | Stick derecho X |
| Joystick izquierda / derecha | ← / → | Cruceta | Cruceta |
| Joystick de la batería (4 direcciones) | Flechas | Cruceta | Cruceta |

- **Mando «Clone Hero»** (predeterminado): el acomodo que Clone Hero 1.1 asigna solo a un mando de Xbox.
- **Mando «estándar»**: el de los instrumentos de Xbox 360, para otros juegos o para asignarlo a mano.
- La **batería** se asigna una vez en el juego: ve [Batería en Clone Hero](#batería-en-clone-hero).
- **Star Power** solo se activa con la barra del juego a la mitad o más. Al levantar el mástil la app da un toque; baja la guitarra para volver a activarlo. Apágalo mientras asignas botones a mano.
- La tecla del whammy se ajusta a la distribución de tu teclado.
- Las teclas solo se envían con **Clone Hero** o **YARG** al frente, así no se escribe en otras ventanas.

## Apagar y ahorrar pila

**Apagar** (abajo a la izquierda), el menú de la bandeja, mantener **+ y −** 2 segundos o ejecutar `UniversalPlasticGuitar.exe --apagar` (sirve para un acceso directo). El control de Wii también se apaga solo tras 5, 10 o 15 minutos sin uso y al cerrar la app, salvo que elijas «Nunca».

## Problemas comunes

| Pasa esto | Haz esto |
|---|---|
| No aparece el control | Cambia las pilas, borra los enlaces (bote de basura), luego **Enlazar** y presiona el botón rojo. |
| «Sin instrumento» | Desconecta y vuelve a conectar firme el cable al control. |
| Se mueve solo o el whammy queda activo | Suelta todo y pulsa **Calibrar** (la mira, en la vista grande). |
| El juego no responde | Haz clic en la ventana del juego. Revisa que sus teclas sean las de la tabla. |
| Entradas dobles | Cierra WiitarThing u otros programas parecidos, y Steam si usas mandos virtuales. |
| No se crea el mando virtual | Ve a **Drivers**, instala ViGEmBus y revisa que hayas desbloqueado el zip antes de descomprimir. |

El registro y los ajustes están en `%APPDATA%\UniversalPlasticGuitar`.

## Estado de la versión 2.0

Probado con hardware en Windows 11: dos controles de Wii a la vez, uno con guitarra y otro con batería, en Clone Hero con mandos virtuales; en versiones anteriores, el enlace desde cero con la guitarra. La lectura de los instrumentos pasa 43 comprobaciones automáticas con datos de ejemplo.

**Aún sin confirmar:** todos los instrumentos que no son de Wii, tres o cuatro jugadores, el whammy y el Star Power por inclinación dentro del juego con esta versión, el uso en YARG, e instalar los drivers, el instalador y el desinstalador en una PC limpia.

## Compilar

No necesitas instalar Visual Studio: usa el compilador de .NET Framework incluido en Windows.

```powershell
powershell -ExecutionPolicy Bypass -File compilar.ps1
```

La primera vez descarga [Nefarius.ViGEm.Client](https://www.nuget.org/packages/Nefarius.ViGEm.Client/) desde nuget.org y los instaladores de los drivers desde GitHub. El resultado queda en `bin\`; con `-Paquete` además arma el zip y el instalador en `dist\`, y con `-Certificado <huella>` firma los `.exe`. El icono se regenera con `herramientas\crear_icono.ps1`, los GIF con `herramientas\crear_gifs.ps1` y los videos con `herramientas\crear_video.ps1` (ambos necesitan [ffmpeg](https://ffmpeg.org/download.html)).

Para comprobar la lectura de los instrumentos: `bin\UniversalPlasticGuitar.exe --probar resultado.txt`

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
| `src/Gestor.cs` | Encuentra instrumentos y reparte los 4 jugadores |
| `src/Dispositivo.cs` | Base común: salidas al juego e inclinación |
| `src/DispositivoWii.cs`, `src/DispositivoHid.cs`, `src/DispositivoXInput.cs` | Wii, USB y Xbox 360 |
| `src/Protocolos.cs`, `src/Pruebas.cs` | Formato de cada instrumento y sus comprobaciones |
| `src/Teclado.cs`, `src/MandoXbox.cs` | Salidas al juego |
| `src/Ventana.cs`, `src/Paginas.cs`, `src/Piezas.cs` | Ventana, secciones y controles |
| `src/Dibujo.cs`, `src/Efectos.cs`, `src/Animador.cs` | Instrumentos en vivo y animaciones |
| `src/Iconos.cs`, `src/IconosTrazos.cs` | Iconos |
| `src/Cuadricula.cs`, `src/Asistente.cs`, `src/Logos.cs`, `src/Guia.cs`, `src/Animaciones.cs` | Pasos animados por consola, GIF y video |
| `src/Probar.cs`, `src/Jugar.cs`, `src/Reporte.cs` | Prueba de botones, abrir el juego y reportes |
| `src/Actualizaciones.cs`, `src/L.cs`, `src/Marco.cs` | Aviso de versión, idiomas y ventana propia |
| `instalador/Instalador.cs`, `src/Desinstalar.cs` | Instalador y desinstalador |
| `src/Drivers.cs`, `src/Descargas.cs` | Instaladores incluidos y enlaces oficiales |
| `src/Tema.cs` | Estilo visual |

## Créditos

- Documentación del protocolo: la comunidad de [WiiBrew](https://wiibrew.org/wiki/Wiimote).
- Formatos de los instrumentos USB y Xbox: [PlasticBand](https://github.com/TheNathannator/PlasticBand), de TheNathannator y colaboradores.
- El «latido» de las guitarras Live fue descubierto por la comunidad ([GHLtarUtility](https://github.com/ghlre/GHLtarUtility), GHLPokeMachine).
- El método de enlace sigue el de [WiitarThing](https://github.com/TheNathannator/WiitarThing).
- [ViGEmBus y ViGEm.NET](https://github.com/nefarius), de Nefarius y colaboradores, y [RB4InstrumentMapper](https://github.com/TheNathannator/RB4InstrumentMapper).
- Iconos de [Material Design Icons](https://pictogrammers.com/library/mdi/) y [Font Awesome Free](https://fontawesome.com). Ver [avisos de terceros](AVISOS-TERCEROS.md).

Proyecto independiente, sin relación con Nintendo, Sony, Microsoft, Activision, Harmonix, Clone Hero ni YARG. Los nombres, marcas y logotipos pertenecen a sus dueños.

## Licencia

[MIT](LICENSE). El logo LAG (`assets/logo-lag.png`) es la marca del autor y no está cubierto por esta licencia.
