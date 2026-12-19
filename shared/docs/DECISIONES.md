# Decisiones de implementación

## 2026-12-17 — Parte B y VexaDesk (D0–D3)

### Config v5 sin romper la v4
`AppConfig.Desk` se agrega con valores por defecto; las configs v4 suben a v5 en la migración existente y se escribe `config.bak.json` antes. `Board.taskbarApps` y `Mode.taskbarApps` son opcionales (null = heredar). Los tokens de escritorio y de Google nunca van a `config.json`: `desk.token` y `calendar.tokens` usan DPAPI y el token además ACL del usuario actual.

### VexaDesk recibe el token por variable de entorno
El Core lanza `VexaDesk.exe` con `VEXA_DESK_TOKEN` en el entorno; VexaDesk no guarda secretos ni los escribe en disco. También acepta `--token` para pruebas manuales. El WebSocket `/desk` valida `Authorization: Bearer` o `?token=`.

### VexaDesk sin XAML de diseño
El proyecto WPF construye las ventanas en C# y solo carga el `ResourceDictionary` generado (`Theme/VexaTheme.xaml`, copiado desde `shared/design/generated` en compilación). Así los tokens siguen saliendo de `shared/design/tokens.json` sin duplicar colores.

### Radios Wi-Fi/Bluetooth con acceso directo de respaldo
El binario WPF no referencia la proyección WinRT de `Windows.Devices.Radios`; el botón central abre los ajustes del sistema (`ms-settings:network-wifi`, `ms-settings:bluetooth`) con una nota visible, como permite la etapa D3 cuando la API no está disponible. La mezcladora usa `audio.set` del Core (volumen maestro, silenciar por app, cambiar salida).

### Calendario en el Core
OAuth 2.0 + PKCE con redirección `http://127.0.0.1:47803/callback` y el Client ID del usuario. Si el refresh falla con `invalid_grant`, el estado pasa a `reauth` y Studio/VexaDesk muestran «Reconectar». No se probó con una cuenta real en esta sesión.

### Landing (03) queda pendiente de la puerta P6
La landing existente compila, pero no hay capturas reales del usuario ni `marketing/features.json` ampliado con funciones ✅ nuevas; no se publicó en Netlify ni se migraron rutas a `/es/` y `/en/` porque eso cambiaría URLs ya publicadas sin las capturas pedidas por el contrato.

## 2026-12-17 — Migración al monorepo Vexa (Puerta P1, Parte A)

### La raíz del repositorio sube a `Vexa/`
El repositorio vivía en `Vexa/VexaDeck/`. Se creó la rama `migracion-vexa` y el tag `pre-migracion-vexa` sobre el estado previo, se movió `.git` a `Vexa/` y recién después se aplicaron los movimientos con `git mv`. `git log --follow` conserva el historial de los archivos movidos.

### Carpetas y decisiones no especificadas en el maestro
- `server/` pasó a `Vexa-Studio/src/` y `Vexa-Studio/tests/`; la solución se llama `Vexa-Studio.sln` (el proyecto y el espacio de nombres siguen siendo `VexaDeck.Server` para no tocar identificadores internos).
- `VexaDeck/` contiene la app Android en la raíz del proyecto Gradle; `VexaDeck/legacy-pwa/` contiene la PWA congelada y `VexaDeck/mobile/` el shell Expo histórico.
- `VexaDesk/` queda reservada con un `README.md` (se implementa en la etapa 02).
- Los scripts de generación de vectores (`shared/protocol/generate-v2-vectors.mjs`) y de íconos/marca (`shared/design/scripts/`) se movieron a `shared/`.
- `netlify.toml` queda en la raíz con `base = "Vexa-Landing"`.
- La lista `VexaPrompts/` y los documentos `VEXADECK_FIX_CONTEXTO*.md` se agregaron a `.gitignore` (material de trabajo, no del repo).

### Nombres visibles (D16 respetada)
- Ejecutable: `VexaStudio.exe` (`AssemblyName`), con `--background` para solo Core y `--studio` para la ventana. La ventana y la bandeja dicen "Vexa Studio".
- Instalador: nombre visible "Vexa", **AppId nuevo**, componente **Vexa Studio** obligatorio y **VexaDesk** opcional (desmarcado). Detecta instalaciones anteriores (VexaDeck/NexoDeck/OpenDeck) y ofrece desinstalarlas.
- Los nombres de artefactos publicados (`VexaDeck-Setup-*.exe`, `VexaDeck-Portable.zip`, `VexaDeck-Android-*.apk`) se mantienen para no romper las descargas de la landing ya publicada.
- Datos: `%AppData%\Vexa`; en la primera ejecución se **copia** la configuración de `%AppData%\VexaDeck` (o se reutiliza su ruta personalizada) sin borrar el original.
- No se renombraron `vexadeck://`, `_vexadeck._tcp`, `applicationId app.vexadeck.android`, `NAMESPACE`, la criptografía v2 ni los campos del protocolo. La app Android sigue mostrándose como "VexaDeck".

### Tokens generados
- `shared/design/tokens.json` agrega proporciones, escala áurea web/app/espaciado, tamaño de isla, buscador y barra.
- Tres generadores: `generate-css.mjs` (Studio), `generate-compose.mjs` (Android) y `generate-xaml.mjs` (WPF, salida `shared/design/generated/VexaTheme.xaml` hasta que VexaDesk tenga proyecto). `generate-tokens.mjs` corre los tres.
- `brand.json` sigue usando `name: "VexaDeck"` porque la landing deriva de ahí sus textos y los nombres de descarga; se agregó el mapa `products` y la ruta `designSystem` nueva.

### Skills
`skills/engineering/superpowers/brainstorming/SKILL.md` existe en `Skills-Optimized` pero su flujo pide una conversación de diseño previa; el maestro ya trae el plan cerrado y el usuario pidió ejecutar P0 y P1. Se registra como no aplicada en esta corrida.


## 2026-12-07 — Contexto automático (app → botonera → modo)

### Una sola fuente de verdad y un mensaje atómico
El contexto se decide en un `ContextResolver` puro y se guarda **por dispositivo** en
`ContextService`. El celular nunca deduce el contexto ni responde a un cambio con `mode.set`:
recibe `context.changed { seq, boardId, modeId, ... }` y aplica botonera y modo en una única
actualización. `seq` es monótono por dispositivo y los frames viejos se descartan. Los clientes
viejos siguen recibiendo `board.changed`/`mode.changed`, pero derivados del mismo resolver.

### `appMap` global en lugar de `appBoards` por modo
Una app asignada en un modo no existía para los demás y `board.match` era un segundo camino de
asignación. La config v4 vuelca ambos a `appMap` y los limpia (con backup y reporte de conflictos).
Las apps sin asignación usan `autoSwitch.fallback` (`keepMode` por defecto, `baseMode` para volver
al modo por defecto). El modo de cada tablero sigue mandando: `Board.modeId`.

### El candado manual se libera al cambiar de app
Un toque de modo en el celular ya no reescribe el modo global: arma un candado por dispositivo con
la app activa en ese momento. Mientras esa app siga en primer plano se respeta; al cambiar de app
vuelve a decidir el resolver. El pin de botonera sigue siendo un candado explícito y por dispositivo.

### Transitorios de Windows
La barra, el escritorio, Alt-Tab, el menú Inicio, la búsqueda y el propio VexaDeck no cambian el
contexto. Se detectan por proceso y por clase de ventana (`GetClassName`), porque `explorer.exe`
también es el Explorador de archivos real. El watcher ya resolvía ventanas UWP vía
`ApplicationFrameHost`.

### Traza opt-in
`--trace-context` o Studio → Sistema → «Registrar contexto» escriben `logs/context.trace.log`
(rotación a 2 MB). Es apagada por defecto para no generar I/O permanente.

### Verificación
24 tests de servidor (resolver, migración, servicio con dos celulares y ráfagas) y 4 de Android
(reducer). La migración se probó sobre una copia de la config real. La prueba con el APK en un
teléfono queda pendiente de hardware y está listada en `shared/docs/DIAGNOSTICO-CONTEXTO.md`.

## 2026-12-07 — Modo en el celular, catálogo de apps y barra de telemetría

### El APK publicado era anterior al arreglo del modo
El log del Core mostraba el cambio correcto (`Botonera activa: chrome` seguido de
`Modo activo (auto): mode_normal`), pero el celular seguía en el modo anterior. El
motivo no estaba en el servidor: el APK del release se compiló el 6/12 a las 14:11
y el manejo de `modeId` en `board.changed` se agregó a la app en el commit de las
14:18, que nunca se empaquetó. Por eso el mixer (servidor) funcionaba y el modo
(que se aplica en el cliente) no. Se recompila el APK y, para que el modo no
dependa de un solo campo, la app también lo deduce de `board.modeId` en la
configuración y, si falta, del modo por defecto. La telemetría del Core se filtra
ahora por el modo del resolver y no por el `activeModeId` guardado en el
dispositivo, que quedaba viejo después de un cambio automático.

### El catálogo de apps no tiene tope
La lista de apps instaladas se ordena alfabéticamente y el panel de Studio
mostraba sólo las primeras 120 entradas, por eso terminaba en la «S» y XAMPP
(«X») nunca aparecía. El catálogo ya enumeraba el Menú Inicio completo y
`shell:AppsFolder`; el recorte era puramente de la vista y se quitó (el contenedor
ya tiene scroll propio).

## 2026-12-06 — Mezclador y modo por botonera

### Un solo hilo (MTA) para Core Audio
El mezclador devolvía cero apps y el log repetía `Interfaz no compatible
(0x80004002 E_NOINTERFACE)` al leer las sesiones. La causa no era la enumeración
de dispositivos: el Core arranca con `[STAThread]` y crea `MMDeviceEnumerator` y
los `MMDevice` ahí, pero el loop del mezclador y los handlers de WebSocket corren
en el thread pool (MTA); usar esos objetos COM desde otro apartamento falla. En
vez de crear un enumerador por llamada, todos los objetos de Core Audio viven en
un único hilo MTA propio de `AudioService` y cada método público encola su trabajo
ahí (con `GetAppSessions`, `audio.app` y el volumen maestro funcionando otra vez).

### La botonera decide el modo; sin modo asignado es Normal
El modo ya no depende de lo último que eligió el celular: al cambiar de botonera
el servidor toma `board.modeId` y, si la botonera no tiene uno (o el modo se
borró), usa el modo por defecto (Normal). `board.changed` resuelve ese mismo valor
antes de mandarse, y `welcome` usa el modo del resolver en lugar del
`activeModeId` guardado por dispositivo, que era el que devolvía un modo viejo
(por ejemplo Gaming) al reconectar.

## 2026-12-06 — Pantalla de encendido y arranque con Windows

### 12 segundos antes de ofrecer el encendido remoto
La app sigue reintentando la conexión como siempre; recién a los 12 s sin PC se
atenúa a negro y aparece un único botón de encendido. Es el tiempo que tarda un
arranque normal de Windows en levantar el Core, así que un reinicio rápido no
muestra la pantalla. El botón manda el paquete mágico de wake-on-LAN a la MAC que
la PC publica en `welcome.mac` y a la dirección de broadcast de la red; no hay
forma de encender una PC apagada por WiFi 2.4 GHz ajeno a la red ni por USB, y
eso queda dicho en la propia pantalla cuando falta la MAC.

### Inicio con Windows por clave Run del usuario
La tarea programada del instalador (`schtasks /sc onlogon`) podía no crearse sin
administrador y el ícono de la bandeja quedaba invisible. Ahora el instalador
escribe `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` con
`VexaStudio.exe --background`, Studio lo puede consultar/cambiar en caliente
(`GET/POST /api/admin/startup`) y la bandeja se re-registra cuando Explorer
recrea la barra (`TaskbarCreated`).

## 2026-12-05 — VexaDeck 2.0.0

### Versión 2.0.0 en lugar de 1.0.0
El blueprint cerraba en 1.0.0, pero el repositorio ya había publicado 1.1.2: bajar el
número rompe la comparación del instalador y la actualización del APK. Se usa **2.0.0**
para que la migración a Modos/widgets/app nativa sea monótona respecto de las versiones
ya distribuidas. `versionCode` 20000.

### Studio como app React servida por el Core
Studio no reutiliza el panel viejo (`wwwroot/admin.html`, JavaScript vanilla): se
escribió una app React + Vite (`Vexa-Studio/studio-web/`) que consume la API de loopback y se
publica en `wwwroot/studio`. El panel viejo se conserva para funciones heredadas,
pero `/studio` también exige loopback en el middleware.

### La app Android no usa WebView
Se implementó en Kotlin + Compose con su propio cliente del protocolo v2/v3
(`V2Crypto.kt`, `VexaClient.kt`). La `deviceKey` se guarda cifrada con AES-GCM del
Android Keystore y los tests JVM corren los mismos vectores que el servidor.

### Firma del APK con una clave de release versionada
El release 2.0.0 se firmó, en un principio, con `signingConfigs.debug`. La clave de
depuración vive en `~/.android/debug.keystore` y cambia en cada máquina, así que el
APK del CI y el local tenían firmas distintas: instalar uno sobre el otro falla con
conflicto de firma, y el instalador queda rechazado sin más explicación. Ahora
`VexaDeck/app/vexadeck-release.keystore` (alias `vexadeck`) se versiona a propósito y
`build.gradle` firma con v1/v2/v3; los secretos `-Pandroid.injected.signing.*` siguen
reemplazándola en el CI si están definidos. Como la firma cambió respecto del primer
APK publicado, hay que desinstalar una copia previa de 2.0.0 antes de instalar esta.

### Errores de compilación del scaffold
`VexaDeck/app/build.gradle` tenía contenido Kotlin DSL en un archivo Groovy y el
`compileSdk` no se leía; se reescribió en Groovy. El instalador y `build.ps1` seguían
apuntando a `net8.0` y a `VexaDeck.Server.exe`: ahora publican `VexaStudio.exe` sobre
`net10.0-windows10.0.19041.0`.

### Alcance no implementado en esta versión
M8 (varias PCs simultáneas y USB/ADB dentro de la app nativa) y los tests de capturas
quedan documentados como pendientes en `shared/docs/ESTADO-ACTUAL.md`; no se agregaron
funciones fuera del blueprint.

## 2026-12-04 — identidad visual y sitio

### El sistema visual vive en `shared/design/tokens.json`
El sitio no inventa colores: `Vexa-Landing/src/styles/global.css` declara en `@theme` los mismos valores
que `shared/design/tokens.json`, para que Android y Studio puedan consumir la misma fuente cuando se
implementen. Se adoptó el sistema "Obsidiana + Brasa" del plan (`shared/docs/PLAN-V1.md`, sección 10):
fondo obsidiana, un solo acento cálido y turquesa reservado a estados correctos.

### Las maquetas del sitio son vistas de diseño, no capturas
La app publicada sigue usando la interfaz anterior (perfiles y tema neón). Para no mostrar capturas
de una UI que ya no representa la identidad, la galería usa maquetas HTML construidas con los tokens
nuevos y el texto las presenta como "vista de diseño de la interfaz". Cuando la app nativa y Studio
existan, se reemplazan por capturas reales.

### Tipografía
Se empaquetaron Geist y Geist Mono (SIL OFL) como `woff2` en `Vexa-Landing/public/fonts/`, sin CDN, para
cumplir la promesa de cero llamadas a internet del sitio y de la app.

## 2026-11-17 — v0.2.0

### M3: arrastrar y reposicionar sin `@dnd-kit`
El editor de grillas del panel es JavaScript vanilla alojado en `wwwroot/`, no React: usar
`@dnd-kit` habría exigido portar el editor completo a la app Vite. Se implementó con
Pointer Events (umbral de 6 px con mouse, pulsación larga de 150 ms en táctil), un clon
con `position: fixed` que hace de `DragOverlay` y las mismas reglas de `gridRules.js`
que el servidor replica en `GridService`. La API queda igual: mover, intercambiar,
rechazar si no cabe y resaltar el destino.

### M3: guardado y deshacer
Cada movimiento se persiste con `POST /api/admin/config` (escritura atómica por archivo
temporal + `File.Move` y backup `config.bak.json` en `ConfigService.Save`) y el servidor
difunde `config.updated` para que el celular se actualice sin reconectar. El deshacer
vive en memoria del panel: pila de hasta 20 copias de las páginas del perfil activo.

### M5: `InvariantGlobalization` no se activó
El resto de E2 se aplicó y midió, pero `InvariantGlobalization` quedó en `false`:
`AppCatalogService` ordena con `StringComparer.CurrentCultureIgnoreCase` y la UI y los
logs formatean fechas y números en español. El servidor idle quedó en 8,8 MB, así que la
ganancia potencial no justificaba el riesgo de cambiar textos y ordenamientos.

### M5: `System.GC.ConserveMemory=3`
Se eligió el valor bajo del rango sugerido (3–5). VexaDeck prioriza la latencia de
actions (< 50 ms) sobre el último megabyte: valores más agresivos ceden CPU al GC.

### M5: E4 acotado a lo que aporta
La telemetría se serializa una vez por tick para todos los clientes y cada cliente omite
el frame si el anterior sigue en vuelo (descarta lo atrasado en vez de acumularlo). No se
reemplazó la serialización por `Utf8JsonWriter` con buffers propios: el payload ronda los
300 bytes por segundo y el cambio no aportaba memoria pero sí riesgo sobre el protocolo.

### M5: el entorno de WebView2 se libera con el control
`CoreWebView2Environment` no expone `Dispose` en el SDK 1.0.4314.35. Al destruir el
control se libera `CoreWebView2` y el entorno nativo se cierra con él; el
`UserDataFolder` se conserva para no perder estado al reabrir.

## 2026-11-16

### M1 & M2: Esqueleto, Red Local y Certificados

- El panel de escritorio usa una sola UI web alojada por Kestrel y embebida mediante WebView2 sin duplicar código nativo.
- El puerto 47801 limita las conexiones a rangos privados y loopback; el 47802 escucha solo en loopback. El panel de administración se bloquea por IP en los puertos LAN con `403 Forbidden`.
- Autoridad Certificadora (CA) local creada mediante `CertificateService` con exportación de `ca.crt` y generación dinámica de certificados de servidor con Subject Alternative Name (SAN) para todas las IPs locales detectadas.
- Emparejamiento por código QR de un solo uso con 5 minutos de validez. Tokens almacenados únicamente como hash SHA-256.

### M3: Telemetría y Cliente Base PWA

- Telemetría implementada con LibreHardwareMonitor en C# para CPU/GPU y contadores de red pasivos vía `NetworkInterface.GetIPv4IPv6Statistics()`.
- Cliente móvil desarrollado con React 18, Vite, TypeScript y Tailwind CSS, con soporte para layout horizontal (4x3 + 2 medidores por lado) y vertical (2x2 arriba + 3x4).

### M4: Acciones, Atajos y Audio

- Simulación de teclas físicas mediante `SendInput` con soporte para hotkeys complejas (`ctrl+shift+esc`, `win+d`, etc.) y texto Unicode arbitrario.
- Control de audio WASAPI con NAudio: volumen maestro y mutear con callback en tiempo real (`AudioEndpointVolumeNotificationDelegate`) para sincronización bidireccional.

### M5: Detección y Cambio Automático de Perfiles

- Detección de ventana activa mediante hook nativo `SetWinEventHook(EVENT_SYSTEM_FOREGROUND)` con debounce de 150 ms para evitar sobrecarga.
- Manejo especial de apps UWP: cuando la ventana principal pertenece a `ApplicationFrameHost.exe`, se enumera la jerarquía de ventanas hijas con `EnumChildWindows` para obtener el proceso real.
- Servicio de íconos (`IconService`): extracción de íconos de ejecutables en formato PNG 128x128 con caché por hash SHA-256 en `<DataDir>\icons\`.

### M6: Utilidades y Seguridad

- Portapapeles bidireccional con listener Win32 `AddClipboardFormatListener` alojado en un hilo STA en segundo plano sin ventana visible. Historial limitado a 10 entradas y solo en memoria (nunca se escribe a disco).
- Integración con Windows Media Controls (GSMTC) para widget _Now Playing_ y extracción de carátula de álbum.
- Ejecución estricta de scripts: whitelist limitada a archivos `.vbs` dentro de `<DataDir>\scripts\` y validación anti-path traversal con `Path.GetFullPath`.

### M7: Panel de Configuración

- Panel visual interactivo con editor de grilla, selector de páginas, modal de edición de botones, vinculación rápida de procesos a perfiles y exportación/importación de `config.json`.
- Notificación reactiva: todo cambio guardado en el admin emite un broadcast `config.updated` sobre WebSocket a todos los clientes móviles conectados.

### M8: Pulido, Alertas y OLED

- Alertas de temperatura de CPU y GPU (>85°C) con pulso visual rojo y vibración de alta intensidad con cooldown de 30 segundos.
- Modo OLED con fondo `#000` y atenuación de pantalla por inactividad tras 1, 3 o 5 minutos con despertar al primer toque sin ejecutar comandos.
- Modo reordenar botones desde el móvil mediante pulsación larga (600 ms) y animación de wobble.

### M9: Instalador y Empaquetado

- Script Inno Setup 6 (`Vexa-Studio/installer/VexaDeck.iss`) para instalación desatendida con creación de reglas de firewall y tarea programada de inicio con privilegios elevados (`schtasks /rl highest`).
- Versión portable con detección de `portable.flag`.
- Script de automatización integral `Vexa-Studio/installer/build.ps1` que compila frontend, publica backend y genera el instalador y zip portable.

---

## Ronda 2 del contexto (2026-12-07)

- **Un escritor por conexión, no solo un candado**: el contador firmado se asigna dentro del `SendAsync` de un único `RunWriterAsync` alimentado por `OutboundChannel`. Así el orden del cable y el del contador no pueden discrepar aunque la telemetría y el contexto salgan de hilos distintos (J6).
- **Los mensajes de control nunca se descartan**: `OutboundChannel` limita a uno la telemetría pendiente y encola siempre `welcome`, `context.changed`, `config.updated`, `alert` y `context.ack` (J7).
- **`epoch` en el contexto**: el `seq` es monótono dentro de una sesión del Core, no entre reinicios. El celular adopta el `epoch` de cada `welcome` y reinicia `lastSeq`; con otro `epoch` acepta un `seq` menor (J10).
- **El hook tiene hilo y bucle propios** (independiente de la bandeja y de Studio) y **sondeo de respaldo cada 500 ms**; el delegado se deja en una raíz estática (J1–J3). En la versión anterior el hook vivía en el hilo de la bandeja, que sí bombea mensajes: no era la causa del fallo, pero dependía de ese detalle.
- **`context.ack` después de dibujar**: el servidor deja de adivinar si el celular aplicó el cambio; registra `applied`, el `seq`, el `epoch` y el motivo del descarte en la misma línea de tiempo (`corrId`) que la detección.
- **El reducer valida ids**: un `boardId`/`modeId` que el celular no conoce se descarta con motivo, se confirma con `applied=false` y se pide `resync` en vez de ignorarlo en silencio (J14).
- **Vectores compartidos en `shared/protocol/vectors/`**: un solo archivo lo escribe C# y lo parsea Kotlin con el deserializador real, para que un renombre no rompa solo un lado (J11).
- **El autotest no se marca como validado sin teléfono**: `shared/docs/DIAGNOSTICO-CONTEXTO-R2.md` separa lo probado en esta PC de lo que falta en hardware.

---

## Inventario de funciones — Parte 2 (2026-12-07)

- **Solo cuenta la evidencia, y la evidencia se escribe**: `shared/docs/FUNCIONES.md` usa tres estados y cada fila lleva test, medición o paso manual. Un ⚠ significa «existe y compila pero no pasó por hardware»; no se puede publicar. Los ítems sin evidencia posible se marcan ❌ aunque el campo exista en la config (vibración de alertas, reordenar botones desde el celular).
- **`Vexa-Landing/marketing/features.json` es solo la lista de ✅**: 19 ítems verificados hoy. Se agregan los ⚠ cuando `shared/docs/PRUEBAS.md` se corra en hardware y se anote la fecha; así la landing nunca adelanta una función no probada.
- **Los números se cuentan, no se estiman**: 26 acciones (`shared/actionSchemas.json`), 9 widgets (`HomePage.kt`), 8 secciones de Studio (`App.tsx`), 3 modos y 6 botoneras semilla, 49 rutas internas. El script de conteo queda descrito al pie de cada tabla.
- **El inventario no promete lo que el cliente viejo hace**: la PWA v1 sigue congelada y no tiene Modos, widgets ni contexto automático, por eso figura en «Lo que NO hace».
- **`Vexa-Landing/marketing/CAPTURAS.md` depende de la pasada manual**: se escribió la lista exacta (archivo, preparación, resolución y contenido) pero no se generaron capturas: sin teléfono no hay nada que fotografiar de forma honesta.

---

## v0.3.0

- **App Android con Expo + WebView**: se reutiliza el cliente web dentro del APK en lugar de reescribir la UI en React Native. Todo lo nuevo del cliente aparece automáticamente en la app.
- **Red en la capa nativa**: el WebView no abre sockets; el bridge JSON es la única vía. Así el APK controla reconexión, USB y Wake-on-LAN.
- **`ws://` con mensajes firmados**: no se instala ninguna CA en el celular. Se acepta que el contenido no viaje cifrado y se documenta la limitación en README/SECURITY.
- **`applicationId` en un solo lugar**: `VexaDeck/mobile/app.config.ts` exporta `APPLICATION_ID`.
- **mDNS sin dependencia**: se implementó un responder mínimo de `_vexadeck._tcp.local` en lugar de sumar una librería, para no crecer el instalador ni arriesgar incompatibilidades.
- **USB con ADB opt-in**: ADB nunca se redistribuye; se descarga solo si el usuario toca el botón, desde `dl.google.com`.
- **Wake-on-LAN desde la app** (pedido explícito del usuario, aunque el documento lo dejaba fuera de alcance): el magic packet lo envía el celular por UDP a los broadcasts locales, porque el servidor está apagado cuando hace falta. Requiere la MAC, que se entrega en el QR de emparejamiento.
- **Límite de 5 conexiones simultáneas**: la app conecta las primeras cinco PCs emparejadas; las demás quedan offline hasta que se las active.
- **Vectores compartidos**: en vez de un proyecto xUnit nuevo, la verificación C# vive en `--verify-v2` y se ejecuta con el mismo JSON que usa Jest.
- **USB Modo B (tethering) queda para 0.3.1**: el Modo A por ADB cubre el caso principal y no requiere activar el anclaje cada vez. El modo B necesita reglas de firewall por subred del adaptador RNDIS y pruebas en hardware variado.
- **El APK no se compiló en este entorno**: no hay Android SDK ni JDK 17 acá. El código, el workflow y la documentación quedan listos; el primer APK firmado sale del workflow `release-android` o de `shared/docs/ANDROID.md`.

## Landing etapa 03 (2026-12-17)

- **Se mantienen `/` y `/en/`**: no se migra a `/es/` para no romper enlaces publicados; el pedido de rutas queda pendiente de decisión del usuario.
- **Capturas reales rotuladas**: las capturas de Vexa Studio y VexaDesk llevan «Captura real»; las pantallas de celular siguen como maqueta rotulada «Vista de diseño» porque no había celular conectado. No se simulan capturas reales con maquetas ni IA.
- **VexaDesk se presenta como «en pruebas de hardware»** y no como función publicada: no entra en `features.json` ni en las descargas.
- **Rendimiento en la landing**: solo cifras medidas (Core en reposo 8,8/16,4 MB; VexaDesk Debug 79,4 MB y 0,12 % de CPU). Lo no medido se declara pendiente.

## VexaDesk: radios y reinicio de Explorer (2026-12-17)

- **Wi-Fi y Bluetooth con `Windows.Devices.Radios`**: los botones del panel central leen el estado del radio y lo encienden o apagan con `SetStateAsync`. Si el sistema niega el cambio (equipo administrado, modo avión o sin radio), se abren los ajustes de Windows como respaldo. No se agregó ninguna dependencia: la API viene con el SDK de Windows del proyecto.
- **`TaskbarCreated`**: la ventana de la barra escucha el mensaje que Explorer emite al recrear la barra nativa, vuelve a registrar el AppBar y oculta la barra nueva. No se probó reiniciando Explorer en esta sesión.
- **Restauración de la barra**: el JSON de recuperación se lee con las mismas opciones camelCase en Core y VexaDesk, y solo se vuelve a mostrar la nativa si estaba visible antes de ocultarla.
- **WebSocket `/desk`**: el estado inicial, los `ack` y las difusiones comparten el candado de `DeskService.SendTo`; antes podían escribir a la vez sobre el mismo socket.

## 2026-12-18 — VexaDesk = Bloom (fork GPL-3.0) conectado a Vexa Studio (etapa 04)

### El WPF D0–D3 se retira
El documento `VEXA_04_VEXADESK_BASADO_EN_BLOOM.md` reemplaza a `VEXA_02_VEXADESK.md`. Se eliminó el proyecto WPF (commit `4b03a94`) y se incorporó Bloom **v3.9.2** con `git subtree add --prefix=VexaDesk https://github.com/little-systems/bloom v3.9.2` (commit `696ce8b`, historial conservado, sin squash). Los binarios y la documentación de la etapa 03 se mantienen como histórico.

### Repositorio canónico
El README de Bloom enlazaba a `SehajveerSingh2005/bloom`, pero el encabezado y el remoto de subtree es `little-systems/bloom`; ambos responden con los mismos commits. Se fijó el tag `v3.9.2` (`769673eea721f60c11a07b8d694f264091b73565`). Registrado en `VexaDesk/UPSTREAM.md`.

### Licencia
`VexaDesk/` queda bajo GPL-3.0 con `LICENSE` y avisos de copyright intactos. El resto del monorepo (Core, Studio, VexaDeck, Landing) se comunica con VexaDesk solo por WebSocket local. La licencia del resto del monorepo la decidió el usuario el 2026-12-18: **GPL-3.0-only para todo Vexa** (ver la sección siguiente).

### Decisiones de implementación
- **Carpeta de datos (C3):** `utils::config_dir()` devuelve `%APPDATA%/vexadesk/` y reemplaza todas las llamadas a `app.path().app_config_dir()`. Al arrancar se copian `settings.json` y `pinned_apps.json` de `%APPDATA%/bloom/` si faltan; no se borra nada de Bloom.
- **C2 sin rastros:** se quitaron `tauri-plugin-updater`, la comprobación de arranque y `bloom.sehaz.space` de la CSP; `useAnnouncement.ts` devuelve vacío y el comando `install_update` responde con error explicativo. Los tres comandos siguen registrados para no romper la UI.
- **C4:** mutex `VexaDeskSingleInstance`; si `BloomSingleInstance` existe se muestra un aviso y se sale.
- **C6:** `VexaDesk.exe --restore-taskbar` y el atajo `Ctrl+Alt+Shift+T` ejecutan `restore_taskbar_cli()` y salen. El Core (`DeskSupervisor`) ejecuta `VexaDesk.exe --restore-taskbar` en `Stop()` y en `OnProcessExited` antes de `TaskbarRecovery.Restore`, y pasa `VEXA_DESK_TOKEN` y `VEXA_DATA_DIR`.
- **F3:** cliente WebSocket propio en Rust con `tungstenite` (MIT/Apache-2.0, compatible con GPL-3.0), solo a `127.0.0.1:47802`. El token se lee de `VEXA_DESK_TOKEN` o de `desk.token` con DPAPI (`CryptUnprotectData`); nunca llega al frontend. La CSP no cambia y no se agregan orígenes.
- **F4:** lógica pura en `src/dock/boardApps.ts` con 7 tests (`bun test`). El dock usa las apps de `context.taskbar.apps`; el resto de ventanas queda en un acceso "Otras ventanas". `pinned_apps.json` no se toca.
- **F5:** Bloom 3.9.2 no tiene `bloom-notch-default-panel` ni catálogo de idiomas. El panel de agentes es un modo nuevo de la isla (`agents`) accesible con la rueda; los textos nuevos usan `src/locales.ts` (es/en según el idioma del sistema; las cadenas originales de Bloom siguen en inglés). El alta de eventos usa `calendar.add`; el estado `reauth` muestra "Reconectar" y abre `VexaStudio.exe`. El pomodoro es el de Bloom y al terminar envía `pomodoro.event`. Las alertas críticas quedan hasta "Entendido". El Core ahora envía los últimos `agent.event` al conectar.
- **F7:** preajuste "Tema Vexa" en Ajustes → Apariencia (modo `custom`, `#FF7A3D`, opacidad 0.85, saturación 0.55, brillo 0.12; no se aplica por defecto). `bloom-vexa-accent-follow-mode` aplica `--bloom-accent` solo mientras está activo.
- **F8** (buscador) no se implementó: es opcional y requiere medición de memoria previa.
- **Landing:** las capturas de VexaDesk de la etapa 03 son del build WPF anterior; se rotulan como versión anterior y la tarjeta de VexaDesk dice "Basado en Bloom (GPL-3.0)" con enlace. No hay capturas nuevas del fork todavía.

## 2026-12-18 — Licencia definitiva: GPL-3.0-only para todo Vexa (decisión del usuario)

El usuario decidió que **todo el monorepo Vexa** (Core, Vexa Studio, VexaDeck, VexaDesk, Vexa-Landing, `shared/` y documentación) se distribuya bajo **GPL-3.0-only**, igual que VexaDesk (fork de Bloom v3.9.2).

- `LICENSE` en la raíz reemplaza al texto MIT anterior por la GPL-3.0 completa (misma copia que `VexaDesk/LICENSE`).
- Se agregó `LICENSE` (GPL-3.0) en `Vexa-Studio/`, `VexaDeck/` y `Vexa-Landing/`; `VexaDesk/LICENSE` y los avisos de copyright de Bloom quedan intactos.
- `package.json` de Studio, la PWA, la landing y la app móvil heredada declaran `"license": "GPL-3.0-only"`.
- `README.md` y `README.en.md` indican GPL-3.0-only para todo Vexa; `THIRD-PARTY-NOTICES.md` lo declara arriba de la lista de terceros.
- La atribución a Bloom (GPL-3.0) se mantiene en la documentación, la landing y Acerca de.
- Cambio de marca en la app: los textos visibles para el usuario de VexaDesk que decían "Bloom" pasan a "VexaDesk" (títulos, menús del dock, Ajustes, diálogos, icono por defecto). La documentación sigue nombrando a Bloom.

## 2026-12-18 — VexaDesk: isla, barra, iconos Vexa y dos releases

- **Isla siempre arriba:** el detector de ventanas ya no oculta la isla cuando una app normal o maximizada se superpone a su zona; solo la pantalla completa la oculta. Además se reafirma `HWND_TOPMOST` cada ~2 s si no hay pantalla completa.
- **Barra de tareas:** las ventanas `main`, `dock` y `overlay` tienen `skipTaskbar`; la ventana de Ajustes solo aparece en la barra de tareas mientras está abierta (`set_skip_taskbar(false)` al abrir, `true` al cerrar).
- **Dock:** botón de Inicio a la izquierda fijo, apps del usuario en el centro y botón de Ajustes a la derecha, con ranuras laterales iguales para que las apps queden centradas.
- **Iconos propios:** se reemplazaron los iconos de Bloom por variantes de la grilla 3×3 de Vexa (por defecto, Brasa, Obsidiana y Menta), un icono de Ajustes y el set de iconos de la app (Tauri). Los textos visibles que decían Bloom pasan a VexaDesk; en Acerca de se mantiene la atribución a Bloom (GPL-3.0). El pedido de iconos para Claude quedó en `VexaPrompts/VEXA_05_CLAUDE_ICONOS.md`.
- **Releases:** se borraron los releases anteriores. Hay dos: el rodante `latest` (nombre `Vexa 1.0.0`, marcado como latest, solo archivos sin versión en el nombre, al que apunta la landing) y el completo `v1.0.0` (todos los archivos, con y sin versión en el nombre; no se actualiza solo, se crea uno nuevo con cada cambio).
- **build.ps1:** ahora recompila VexaDesk siempre (antes reutilizaba un exe viejo y publicaba textos anteriores, como "Bloom Dock").
