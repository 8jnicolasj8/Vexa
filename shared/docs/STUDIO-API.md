# API de Studio (solo loopback)

Studio corre en `http://127.0.0.1:47802`. El middleware rechaza cualquier
petición que no venga de loopback o que use otro puerto. No hay autenticación
adicional: el puerto solo escucha en localhost.

## Lectura

| Método | Ruta | Respuesta |
|---|---|---|
| GET | `/api/health` | `{ ok, version, … }` |
| GET | `/api/admin/overview` | `{ config, ip, ports, connectedDevices, dataDir, running }` |
| GET | `/api/admin/config` | `AppConfig` v3 completo (incluye `devices`) |
| GET | `/api/admin/telemetry` | `{ "cpu.load": 12.3, … }` |
| GET | `/api/admin/devices` | lista de dispositivos con `connected` |
| GET | `/api/admin/apps?source=all` | apps instaladas y en ejecución |
| GET | `/api/admin/processes` | procesos con ventana |
| GET | `/api/admin/action-schemas` | catálogo de acciones (`shared/actionSchemas.json`) |
| GET | `/api/admin/scripts` | scripts `.vbs` disponibles |
| GET | `/api/admin/pairing/android` | `{ link, qrDataUrl, expiresAt, serverId, pcName }` |
| GET | `/api/admin/config/export` | descarga JSON |
| GET | `/api/admin/audio-devices?flow=output` | dispositivos de audio |
| GET | `/api/admin/host` | identidad de esta PC |
| GET | `/api/admin/wol` | estado de wake-on-LAN |
| GET | `/api/admin/usb` | estado de ADB/USB |
| GET | `/media/art/{hash}.jpg` | carátula cacheada |

## Escritura

| Método | Ruta | Cuerpo |
|---|---|---|
| POST | `/api/admin/config` | `AppConfig` completo. Devuelve `{ ok, warnings, configRevision }`. Es la vía principal para guardar modos, widgets, botoneras, alertas y ajustes. |
| POST | `/api/admin/host` | `{ pcName, pcColor, pcIcon, usbEnabled?, wolEnabled?, wolPort? }` |
| POST | `/api/admin/host/regenerate` | regenera `serverId` (re-emparejar) |
| DELETE | `/api/admin/devices/{id}` | revoca el dispositivo |
| POST | `/api/admin/mode/preview` | `{ modeId }` — cambia el modo activo de los dispositivos conectados y emite `mode.changed` con `by:"studio"` |
| POST | `/api/admin/alert/test` | `{ severity?, text?, metric?, value? }` — emite un `alert` de prueba a los dispositivos |
| POST | `/api/admin/media/source` | `{ source: "auto" \| "spotify" \| "<app>" }` |
| POST | `/api/admin/spotify/…` | conexión opt-in de la Web API (M10) |
| POST | `/api/admin/scripts/test` | `{ file }` |
| POST | `/api/admin/pick-file` | `{ kind: "launch" \| "script" }` abre el diálogo nativo |
| POST | `/api/admin/icon` | `{ target }` extrae el ícono de un `.exe` |
| POST | `/api/admin/system/open-folder` | `{ target: "logs" \| "scripts" \| "icons" \| "data" }` |
| POST | `/api/admin/usb/…` | asistente ADB |
| POST | `/api/admin/show-window` | trae Studio al frente |

## Tiempo real

- `GET /api/admin/telemetry` se consulta cada 1 s mientras Studio está visible.
- Los cambios guardados se difunden a los celulares por `config.updated` y a
  Studio no hace falta notificarle: la respuesta del POST trae la revisión.
- Para la vista previa en vivo de dispositivos: `GET /api/admin/devices` cada
  3 s (o el evento `config.updated` del WebSocket de Studio si se implementa).

## Guardado

`POST /api/admin/config` valida acciones con `actionSchemas.json`, corrige
botones fuera de la grilla y devuelve advertencias. Conserva `devices` si el
cuerpo los omite. Cada escritura:

1. copia `config.json` a `config.bak.json`;
2. escribe atómicamente `config.json.tmp` → `config.json`;
3. incrementa `revision`;
4. difunde `config.updated` a los clientes v1/v2/v3.

Studio debe hacer *debounce* de 300 ms en el diseñador de Home y enviar el
`AppConfig` completo (no parches parciales).

## VexaDesk (config v5)

`AppConfig.desk` guarda `enabled`, `launcher`, `island`, `pomodoro`, `agents`,
`calendar` y `taskbar`. `Board.taskbarApps` y `Mode.taskbarApps` eligen las apps
de la barra propia. Los tokens (desk y calendario) **no** están en `config.json`:
`desk.token` y `calendar.tokens` se guardan con DPAPI y ACL del usuario.

### API para VexaDesk (solo `127.0.0.1:47802`)

Todas exigen `Authorization: Bearer <desk.token>` (o `?token=` en el WebSocket).
Sin token válido responden `401`.

| Método | Ruta | Respuesta |
|---|---|---|
| GET | `/api/desk/config` | `{ config, context }` (sin `devices`) |
| GET | `/api/desk/windows` | `{ windows: [{ hwnd, title, process, path, icon, isForeground }] }` |
| GET | `/api/desk/apps` | `{ apps: [{ name, launch, source, aumid, icon }] }` |
| POST | `/api/desk/notify` | `{ tool, status, title, message, estimated? }` → emite `agent.event` |
| WS | `/desk` | Eventos `config.updated`, `context.changed`, `media.state`, `calendar.state`, `agent.event`, `alert`, `audio.sessions`, `state.update`; comandos `media.cmd`, `audio.set`, `calendar.add`, `favorite.toggle`, `pomodoro.*` |

`VexaStudio.exe notify --tool <id> --status <done|error|waiting|info> --title "…" --message "…"`
lee `desk.token`, hace `POST /api/desk/notify` y sale con código distinto de cero
si el Core no corre (en silencio).

### Administración de VexaDesk desde Studio

| Método | Ruta | Uso |
|---|---|---|
| GET | `/api/admin/desk` | Estado del proceso, token, última conexión y calendario |
| POST | `/api/admin/desk/start` · `/stop` · `/restart` | Controlar VexaDesk |
| POST | `/api/admin/desk/token/rotate` | Rotar `desk.token` y cortar conexiones |
| POST | `/api/admin/desk/test-notify` | Emitir un `agent.event` de prueba |
| POST | `/api/admin/desk/calendar/connect` | `{ clientId }` → abre el flujo OAuth PKCE (loopback `47803`) |
| POST | `/api/admin/desk/calendar/disconnect` · `/refresh` | Desconectar o refrescar eventos |
