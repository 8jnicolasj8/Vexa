# Inventario de funciones — VexaDeck 2.0.0

> Foto del **2026-12-07**, sobre el commit `5766153` (Ronda 2 de contexto).
> Se armó recorriendo el código y las pantallas, **no** los blueprints.
> Los números salen de contar el código o la config; las cifras de rendimiento, solo de
> `shared/docs/RENDIMIENTO.md`.

## Cómo leer la tabla

| Estado | Significado |
|---|---|
| ✅ **Verificada** | Hay un test automatizado que la cubre, una medición real registrada o una verificación manual hecha y documentada. |
| ⚠ **Parcial** | Existe, compila y el código está conectado, pero **todavía no se probó en hardware** (PC + celular reales). También se usa para funciones incompletas: el límite dice qué falta. |
| ❌ **No implementada** | No hay código que la haga. |

**Regla de marketing:** solo los ítems ✅ pueden aparecer en landing, video o publicaciones.
Un ⚠ no se publica todavía; pasa a ✅ cuando se corre `shared/docs/PRUEBAS.md` en hardware y se
anota la fecha. Esto es deliberado: `shared/docs/ESTADO-ACTUAL.md` confirma que hasta hoy solo se
verificaron compilación, protocolo y algunos tests.

Evidencia abreviada:

- `Ctx` → `Vexa-Studio/tests/VexaDeck.Tests/ContextTests.cs` (19 métodos) y `ContextPipelineTests.cs` (7), 32 casos con las teorías.
- `Mig` → `ConfigMigrationTests.cs`.
- `V2` → `shared/protocol/vectors/*.json` + `V2CryptoTest.kt` + `ProtocolVectorsTest.kt`.
- `Red` → `VexaDeck/app/src/test/.../ContextReducerTest.kt`.
- `RAM` → `shared/docs/RENDIMIENTO.md` (medición con `Vexa-Studio/tools/measure-ram.ps1`).
- `Build` → compilación verificada el 2026-12-07 (`dotnet test`: 32/32; `npm run build` OK).

---

## PC

### Instalación y distribución

| Función | Plataforma | Estado | Evidencia | Frase de marketing | Límite conocido |
|---|---|---|---|---|---|
| Instalador Inno Setup con tarea programada sin UAC y reglas de firewall | PC | ⚠ | `Vexa-Studio/installer/VexaDeck.iss`, `Vexa-Studio/installer/build.ps1` | «Instalá y arrancá con Windows, sin configurar nada» | No se regeneró ni se ejecutó el Setup en esta ronda. |
| Versión portable (`.zip`, datos en `data/`) | PC | ⚠ | `Vexa-Studio/installer/build.ps1` | «Llevá VexaDeck en un pendrive» | Sin prueba de ejecución desde el ZIP. |
| Carpeta de datos configurable y backup `config.bak.json` en cada migración | PC | ✅ | `Mig`: `MigrationKeepsUserBoardAndWritesBackup` | «Tus datos son tuyos y nunca se pierden al actualizar» | El backup se escribe en la primera escritura posterior a migrar. |
| Autoarranque con Windows (`--background`) | PC | ⚠ | `StartupService.cs` | «Queda listo desde que encendés la PC» | Depende de la tarea programada del instalador. |
| Bandeja nativa: Abrir Studio · Abrir carpeta de datos · Salir | PC | ⚠ | `Tray/NativeTray.cs` | «Vive en la bandeja, no molesta» | Sin prueba de clic en esta ronda. |

### Studio

| Función | Plataforma | Estado | Evidencia | Frase de marketing | Límite conocido |
|---|---|---|---|---|---|
| Studio como proceso aparte que libera WebView2 al cerrar | PC | ✅ | `RAM`: 0 procesos `msedgewebview2` y **8,8 MB** con la ventana cerrada | «Cerrá Studio y la PC recupera la memoria» | El escenario con ventana abierta ronda 122 MB por el motor WebView2. |
| 8 secciones: Inicio, Dispositivos, Modos, Pantalla, Botoneras, Apps, Telemetría, Sistema | PC | ✅ | `Vexa-Studio/studio-web/src/App.tsx` + build del 2026-12-07 | «Todo el control en una sola ventana» | Sin prueba visual de cada sección en esta ronda. |
| Diseñador de pantalla principal 12×6 con arrastrar y soltar, imán y deshacer/rehacer | PC | ⚠ | `DesignerSection.tsx` | «Armá tu pantalla como un tablero» | Sin prueba de uso en pantalla. |
| Editor de botoneras: grilla 4×3, páginas, carpetas, botones de acción / toggle / fader / carpeta | PC | ⚠ | `BoardsSection.tsx`, `DeckPage.kt` | «Botoneras por capas, sin límite de páginas» | Sin prueba de uso en pantalla. |
| Selector «Modo asignado» por botonera (`Board.modeId`) | PC | ✅ | `Ctx`: `BoardModeDrivesTheMode`, `BoardWithoutModeKeepsCurrentMode` | «Cada botonera puede cambiar el modo de la app» | — |
| Tabla global app → botonera (`appMap`) con modo resultante y detección de duplicados | PC | ✅ | `Ctx`: `AppInAnotherModeStillMatches`, `DuplicateAppAssignmentsAreRejected` | «Asigná apps a botoneras una sola vez» | — |
| Indicador «Contexto actual» (app · botonera · modo) en Apps | PC | ⚠ | `AppsSection.tsx`, `/api/admin/context/live` | «Mirá en vivo qué está decidiendo el servidor» | Sin prueba visual. |
| Interruptor `autoSwitch` y `fallback` (`keepMode` / `baseMode`) | PC | ✅ | `Ctx`: `UnmatchedAppKeepsModeByDefault`, `BaseModeFallbackGoesBackToDefault` | «Vos elegís qué pasa con las apps sin asignar» | — |
| Interruptor «Registrar contexto» y visor de traza | PC | ⚠ | `system.trace`, `ContextTrace.cs` | «Diagnóstico legible cuando algo no cambia» | La traza no se probó desde la UI en esta ronda. |

### Modos y contexto

| Función | Plataforma | Estado | Evidencia | Frase de marketing | Límite conocido |
|---|---|---|---|---|---|
| 3 modos semilla (Normal, Gaming, Creación) con pantalla, botonera, barra y acento propios | PC + Celular | ✅ | `ModeTemplates.cs`, `Ctx` | «Tres formas de usar la PC, listas desde el día uno» | Se generan solo si la config no tiene modos. |
| 6 botoneras semilla (Global, VS Code, Chrome, Spotify, Gamer, Creación) | PC + Celular | ✅ | `ConfigService.CreateDefault`, `GamerProfile/SpotifyProfile/CreationProfile` | «Traé botoneras listas para las apps que ya usás» | Editables o borrables; no son obligatorias. |
| Detección de app activa por hook de Windows + sondeo de respaldo | PC | ✅ | `Ctx`: `HookPollingAndGcSurviveRealWindowSwitches` (verificado en esta PC con `VEXADECK_LIVE_DETECTION=1`) | «Detecta qué app tenés adelante al instante» | Verificado en un solo equipo; falta la pasada con celular. |
| Contexto automático **atómico**: botonera + modo en un solo mensaje, con `seq`, `epoch` y `reason` | Ambos | ✅ | `Ctx` (6 tests de integración), `Red` (8 tests), vectores `context.changed` / `welcome` / `context.ack` | «Modo y botonera cambian juntos, una sola vez» | Falta la prueba manual con teléfono de `Vexa-Studio/tools/context-selftest.ps1`. |
| Candado manual de modo: se respeta hasta que cambie la app activa | Ambos | ✅ | `Ctx`: `ManualModeHoldsOnlyWhileTheSameAppIsInFront` | «Si tocás un modo, se queda hasta que cambies de app» | — |
| Candado de botonera (`board.pin`) con liberación explícita | Ambos | ✅ | `Ctx`: `PinnedBoardWins`, `PinAndReleaseReturnToTheAutomaticContext` | «Fijá una botonera y nadie te la mueve» | — |
| Estado de contexto **por dispositivo** (dos celulares no se pisan) | Ambos | ✅ | `Ctx`: `TwoPhonesKeepTheirOwnContext` | «Cada celular tiene su propio contexto» | — |
| 50 cambios de app en 2 s terminan en la última app, sin mensajes fuera de orden | PC | ✅ | `Ctx`: `RapidSwitchesEndOnTheLastApp` | «Aguanta Alt-Tab a lo loco sin desincronizarse» | — |
| Ignorados transitorios (escritorio, menú Inicio, Alt-Tab, el propio VexaDeck) | PC | ✅ | `Ctx`: `ShellTransientsAreIgnored` | «No se mueve por abrir el menú Inicio» | — |

### Acciones, audio, multimedia

| Función | Plataforma | Estado | Evidencia | Frase de marketing | Límite conocido |
|---|---|---|---|---|---|
| Catálogo de **26 tipos de acción** en configuración (Windows, apps, multimedia, audio, sistema, perfil, navegador, portapapeles) | PC | ✅ | `shared/actionSchemas.json` (26 `kinds`, 10 categorías declaradas, 8 con acciones) | «26 acciones listas, sin programar nada» | Dos categorías (edición, VS Code) están declaradas sin acciones propias: sus atajos se hacen con `hotkey`. |
| Atajos de teclado (`hotkey`) con presets por app | PC | ⚠ | `InputService.cs`, `actionSchemas.json` | «Tus atajos, en un toque desde el celular» | Sin prueba de ejecución en esta ronda. |
| Volumen maestro y por aplicación (WASAPI), mute y cambio de salida de audio | PC | ⚠ | `AudioService.cs` | «Mezclá el volumen de cada programa» | Sin prueba con hardware de audio variado. |
| Widget Reproduciendo por SMTC (cualquier reproductor, sin cuenta) | PC | ⚠ | `NowPlayingService.cs` | «Controlá Spotify sin vincular tu cuenta» | Solo reproductores que expongan SMTC en Windows. |
| Alertas por umbral con enfriamiento, duración mínima y severidad | PC | ⚠ | `LocalServer.EvaluateAlerts`, `AlertRule` | «Avisa antes de que la PC se recaliente» | Sin prueba de disparo real; la vibración del celular no está implementada. |
| Portapapeles bidireccional con historial de 10 elementos en memoria | Ambos | ⚠ | `ClipboardService.cs` (`> 10` recorta) | «Pasá texto entre la PC y el celular al instante» | Historial solo en memoria; se pierde al reiniciar el Core. |
| Scripts `.vbs` con lista blanca y protección de rutas | PC | ⚠ | `ScriptService.cs` | «Automatizá con scripts, sin abrir la puerta de atrás» | Solo scripts declarados en la lista blanca. |
| Iconos de apps extraídos del `.exe` | PC | ⚠ | `IconService.cs` | «Cada app con su ícono, sin cargarlos a mano» | Sin prueba con apps UWP o rutas protegidas. |

### Red, seguridad y plataforma

| Función | Plataforma | Estado | Evidencia | Frase de marketing | Límite conocido |
|---|---|---|---|---|---|
| Canal firmado v2: HKDF + HMAC + contador monótono, con vectores compartidos C# ↔ Kotlin | Ambos | ✅ | `V2`: `pairingKeyAndProofsMatchPublishedVectors`, `signedEnvelopesMatchPublishedVectors`, `ControlFramesSurviveATelemetryFloodInCounterOrder` | «Cada mensaje va firmado y numerado» | — |
| Emparejamiento por QR de un solo uso, con vencimiento | Ambos | ⚠ | `PairingService.cs`, `PairScreen.kt` | «Escaneá una vez y listo» | El flujo completo no se probó con dos dispositivos en esta ronda. |
| TLS local con CA propia y certificados SAN para las IP de la LAN | Ambos | ⚠ | `CertificateService.cs` | «Cifrado de punta a punta, sin nube» | Requiere instalar la CA en el celular (lo hace el flujo de emparejamiento). |
| Descubrimiento por mDNS + barrido de red | Ambos | ⚠ | `MdnsAdvertiser.cs` | «La PC aparece sola en la app» | Sin prueba al cambiar de red en esta ronda. |
| Conexión USB por ADB (opt-in, con descarga del binario) | PC | ⚠ | `AdbService.cs`, `/api/admin/usb/*` | «Si el WiFi falla, mandá por cable» | Solo del lado Core; la app nativa todavía no usa USB. |
| Wake-on-LAN desde el celular | Ambos | ⚠ | `WakeOnLan.cs`, `WakeScreen.kt` | «Encendé la PC desde la cama» | Requiere WoL habilitado en BIOS y en la placa. |
| Consumo: **8,8 MB** en bandeja sin nadie conectado · **16,4 MB** con un celular | PC | ✅ | `RAM`, escenarios B y C | «Menos de 20 MB en reposo» | Medido en un solo equipo, con ventana cerrada. |
| 49 rutas HTTP internas (panel, Studio y emparejamiento) | PC | ✅ | `LocalServer.cs` | — | Solo accesibles desde la PC (`127.0.0.1`), salvo `/api/ident` y emparejamiento. |

---

## Celular (Android nativo)

| Función | Plataforma | Estado | Evidencia | Frase de marketing | Límite conocido |
|---|---|---|---|---|---|
| App nativa Kotlin + Compose, solo horizontal e inmersiva | Celular | ✅ | `AndroidManifest.xml` (`sensorLandscape`), build del APK del 2026-12-07 | «Horizontal, a pantalla completa, sin barras» | Sin instalar en un dispositivo en esta ronda. |
| Dos pantallas por deslizamiento: Principal y Botonera | Celular | ⚠ | `VexaApp.kt`, `DeckPage.kt` | «Deslizá entre tu tablero y tus botones» | Sin prueba táctil. |
| **9 widgets**: Reproduciendo, Reloj, Telemetría, Mixer, App activa, Teclas rápidas, Salida de audio, Portapapeles, Temporizador | Celular | ✅ | `HomePage.kt` (9 ramas), `DesignerSection.tsx` (catálogo de 9) | «Nueve widgets para armar tu pantalla» | Sin prueba visual de los 9 en pantalla. |
| Reproduciendo con carátula, progreso, aleatorio/repetir y controles | Celular | ⚠ | `HomePage.kt` | «Carátula y controles del tema que suena» | Depende del SMTC de Windows. |
| Selector de modos que **espera** el `context.changed` del servidor | Celular | ⚠ | `VexaViewModel.setMode`, `Red` | «El modo lo decide la PC; el celular solo lo muestra» | El reducer está testeado; falta la prueba de toque real. |
| Botonera con faders verticales, carpetas y páginas | Celular | ⚠ | `DeckPage.kt` (slider, folder, páginas) | «Faders y carpetas, como una consola» | Sin prueba táctil. |
| Reordenar botones desde el celular | Celular | ❌ | `VexaClient.reorder` existe, pero ninguna pantalla lo llama | — | El orden se edita en Studio; falta la UI de pulsación larga. |
| Barra de telemetría (6 métricas configurables) | Celular | ⚠ | `ModeTemplates.cs`, `TelemetryBar` | «Tus métricas clave siempre a la vista» | Sin prueba con sensores reales. |
| Utilidades: enviar/pegar portapapeles e historial | Celular | ⚠ | `VexaApp.kt` (`showUtilities`), `sendClipboard` | «Copiá en la PC y pegá en el celular» | Sin prueba entre dispositivos. |
| Banner de alerta crítica | Celular | ⚠ | `AlertBanner` en `VexaApp.kt` | «Las alertas graves te saltan en pantalla» | Solo severidad `critical`; las demás no muestran banner. |
| Vibración en alertas | Celular | ❌ | Permiso `VIBRATE` en el manifest y `AlertRule.vibrate` en la config, pero sin llamadas a `Vibrator` | — | El campo viaja en la config pero no se ejecuta. |
| Modo OLED (fondo negro puro por modo) | Celular | ⚠ | `mode.screen.oled` en `VexaApp.kt` | «Negro real para ahorrar batería en OLED» | Sin medir consumo. |
| Háptico al tocar botones | Celular | ❌ | Sin `performHapticFeedback` | — | — |
| Animación de arranque | Celular | ❌ | — | — | — |
| Diagnóstico de contexto (5 toques en el chip de PC) | Celular | ⚠ | `DiagnosticsSection`, `VexaApp.kt` | «Diagnóstico completo sin cables» | Sin prueba de los 5 toques en dispositivo. |
| Conexión por QR, reconexión automática y pantalla «Encender la PC» | Celular | ⚠ | `PairScreen.kt`, `VexaClient.kt`, `WakeScreen.kt` | «Se reconecta solo; si la PC está apagada, la encendés» | Sin prueba de reconexión real. |
| Varias PCs: guarda la lista y permite olvidarlas | Celular | ⚠ | `HostStore.kt`, ajustes en `VexaApp.kt` | «Todas tus PCs en un solo lugar» | No hay cambio de PC activa desde la app; solo se empareja u olvida. |
| USB en la app nativa | Celular | ❌ | Sin referencias a ADB en `VexaDeck/` | — | El Core ya soporta USB; el cliente nativo no. |
| Accesibilidad: descripciones en íconos principales | Celular | ⚠ | `contentDescription` en controles clave | — | Cobertura parcial, sin auditoría. |

---

## Diferenciales (los 5 más fuertes)

1. **Contexto automático atómico.** La PC decide botonera + modo juntos y el celular hace
   una sola transición. Es lo que ninguna botonera de software hace hoy: no hay dos
   mensajes que puedan pisarse (✅ tests de integración y reducer).
2. **Cero nube, cero cuenta.** Todo va por LAN con TLS propio y QR de un solo uso; el
   APK no habla con internet (✅ vectores de firma; ⚠ prueba de red real pendiente).
3. **Reproduciendo sin login.** SMTC de Windows: Spotify y cualquier reproductor, sin
   vincular cuentas ni Premium (⚠ sin prueba en hardware).
4. **9 widgets + 26 acciones sin programar.** Del reloj y el mixer al lanzador de apps,
   con botoneras semilla para VS Code, Chrome, Spotify y juegos (✅ catálogo contado).
5. **8,8 MB en reposo.** Studio es un proceso aparte que libera WebView2 al cerrar
   (✅ medido con `measure-ram.ps1`).

## VexaDesk (2026-12-17)

> Estado según `reports/p2-2026-12-17.md` y `reports/p3-p5-2026-12-17.md`. Sin prueba en pantalla ni en hardware en esta corrida: todas las funciones de interfaz quedan en ⚠ hasta que el usuario las pruebe.

| Función | Plataforma | Estado | Evidencia | Frase de marketing | Límite conocido |
|---|---|---|---|---|---|
| Sección VexaDesk en Studio (5 pestañas) | PC | ⚠ | `VexaDeskSection.tsx`, `npm run build` OK | — | No se abrió en pantalla. |
| API local `/desk` y `/api/desk/*` con token DPAPI (401 sin token, 200 con token) | PC | ✅ | `DeskTests.DeskApiRequiresTokenAndNotifyReachesDeskSocket` | — | Solo loopback 47802. |
| `vexa notify` → `agent.event` por WebSocket `/desk` | PC | ✅ | Mismo test de integración; `shared/docs/agentes.md` | — | Hooks de Claude Code/Codex no probados con las herramientas reales. |
| Config v5 con `desk`, migración con backup | PC | ✅ | `ConfigMigrationTests`, 35/35 tests | — | — |
| Buscador rápido de apps (atajo global, favoritos, índice Inicio/AppsFolder) | PC | ⚠ | `LauncherWindow`/`AppIndexer`, 11/11 tests de lógica | — | Sin prueba en escritorio ni mediciones. |
| Isla dinámica con 5 módulos y cola de prioridad | PC | ⚠ | `IslandWindow`, tests de cola/inactividad/pomodoro | — | Sin capturas ni prueba visual; calendario real pendiente. |
| Barra propia con AppBar, restauración y atajo de emergencia | PC | ⚠ | `TaskbarWindow`, `TaskbarHost`, `--restore-taskbar` | — | Sin prueba de muerte del proceso; falta manejo de reinicio de Explorer; radios con acceso directo de respaldo. |
| Calendario Google (PKCE + DPAPI + `reauth`) | PC | ⚠ | `CalendarService`, parseo testeado | — | Falta conectar una cuenta real del usuario. |

## Lo que NO hace (honesto)

- **iPhone**: solo existe la PWA v1 congelada, sin Modos, widgets ni contexto automático.
  No hay app nativa de iOS.
- **Solo Windows** en la PC. No hay Core para macOS ni Linux.
- **Sin acceso por internet**: no hay nube, retransmisión ni control remoto fuera de la LAN.
- **USB solo en el Core**: la app Android nativa todavía no transporta por cable.
- **Sin reordenar botones desde el celular**: el orden se define en Studio.
- **Sin vibración ni háptico** en la app nativa, aunque la config tenga el campo.
- **Sin animación de arranque**.
- **Sin cambio de PC activa** desde la app (sí guarda y olvida PCs emparejadas).
- **Spotify sin cuenta**: solo se controla la app de escritorio vía SMTC; no hay
  biblioteca, playlists ni búsqueda.
- **Sin cifras de rendimiento Android**: memoria, fotogramas y latencia toque→acción
  están sin medir; no se publican.
- **Sin métricas de latencia LAN vs USB**: `shared/docs/RENDIMIENTO.md` lo deja explícitamente
  pendiente.

## Pruebas de hardware 2026-12-17 (VexaDesk Debug, Windows 11, 1366×768)

Probado con un celular ausente (0 dispositivos) y el Core de pruebas en `.tmp/hw-data`:

- ✅ Buscador: `Ctrl+Alt+Space` abre; favoritos visibles; Esc y clic fuera cierran; búsqueda "chr" → Chrome, "cod" → VS Code, "calc" → Calculadora (UWP), "note" → Sticky Notes/OneNote (UWP), "bloc" → Bloc de notas; Enter lanza Calculadora y Bloc de notas; traer Chrome al frente funciona.
- ✅ Isla: hover expande 144×36 → 340×210; módulos visibles; `notify --tool X --status done/error` (exit 0) muestra aviso y lista; error preempts done; "Cerrar" descarta; Pomodoro iniciar/pausar funciona (24:54 → 24:35); Calendario muestra "Falta el Client ID de Google.".
- ✅ Barra propia: 560×68 centrada; AppBar reserva el borde inferior; apps por botonera (`chrome`, `gamer`) y acento del modo (brasa/violeta); panel central (Red, Mezclador con volumen general y por app, Resumen); «Otras ventanas» lista y activa ventanas; clic en la barra ya no cambia el contexto (arreglado: `vexadesk.exe` ignorado).
- ✅ Matar `VexaDesk.exe`: el supervisor del Core lo reinicia ~1,5 s después y la barra nativa queda visible; archivo de recuperación escrito.
- ✅/NO PROBADO (implementado después, compilado, sin prueba de hardware todavía): Wi-Fi y Bluetooth con `Windows.Devices.Radios` (encender/apagar con respaldo a ajustes); `TaskbarCreated` para reocultar la barra tras reiniciar Explorer; cierre del panel central al hacer clic fuera; atajo de emergencia `Ctrl+Alt+Shift+T` que cierra VexaDesk.
- ⚠/NO PROBADO: botón Bandeja (la barra nativa está auto-oculta en esta PC: no se observó cambio visible); pantalla completa oculta isla; monitor secundario; OAuth real de Google; evento `[estimado]` por CPU; instalador.
- Arreglos de esta prueba: íconos reales (`IShellItemImageFactory` con IID correcto), Apps Paths de registro para `chrome.exe`, `vexadesk.exe` en `IgnoredProcesses`, `context.changed` a VexaDesk sin celulares, acento del modo en la barra.

## VexaDesk basado en Bloom (etapa 04, 2026-12-18)

Fork de Bloom v3.9.2 (Tauri v2 + Rust + React). Estado de verificación de esta etapa:

| Función | Plataforma | Estado | Evidencia | Notas |
|---|---|---|---|---|
| Compilación VexaDesk (Release) y tests Rust | PC | ✅ | `cargo test` 16/16; `tsc && vite build` OK; `tauri build --no-bundle` OK | — |
| Lógica del dock que sigue a la botonera (`boardApps.ts`) | — | ✅ | `bun test scripts/boardApps.test.ts`: 7/7 | Sólo lógica pura. |
| Core: tests + envío de eventos recientes y `pomodoro.event` | PC | ✅ | `dotnet test`: 36/36 | — |
| Paridad con Bloom en escritorio (isla, dock, overlay, ajustes) | PC | ⚠ NO PROBADO | compila | No se ejecutó en el escritorio del usuario. |
| Dock sigue a la botonera / "Otras ventanas" | PC | ⚠ NO PROBADO | test de lógica | Falta prueba con Core y cambios de app reales. |
| Panel Agentes de IA (`VexaStudio.exe notify`) y alertas | PC | ⚠ NO PROBADO | compila | Falta prueba en pantalla; alertas críticas hasta "Entendido". |
| Calendario: próximos eventos y alta (Google) | PC | ⚠ NO PROBADO | compila | Falta cuenta real y estado `reauth`. |
| Pomodoro envía `pomodoro.event` | PC | ⚠ NO PROBADO | compila | — |
| `VexaDesk.exe --restore-taskbar` y `Ctrl+Alt+Shift+T` | PC | ⚠ NO PROBADO | compila | Falta matar el proceso y reiniciar Explorer. |
| Exclusión mutua con Bloom y carpeta `%APPDATA%/vexadesk/` | PC | ⚠ NO PROBADO | compila | — |
| Tema Vexa y acento del modo (F7) | PC | ⚠ NO PROBADO | compila | No se aplica por defecto. |
| Buscador rápido `Ctrl+Alt+Space` (F8) | PC | ❌ No implementada | — | Opcional, condicionado a medición de memoria. |
| Memoria en reposo del fork | PC | ⚠ NO PROBADO | — | Pendiente de medir (ver `RENDIMIENTO.md`). |
