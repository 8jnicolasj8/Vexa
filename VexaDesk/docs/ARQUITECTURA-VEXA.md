# Arquitectura de VexaDesk (fork de Bloom v3.9.2)

Basado en Bloom (GPL-3.0). Ver también `../UPSTREAM.md`.

## Procesos y ventanas

- `src-tauri/src/main.rs` — entrada Tauri v2. Crea el mutex `VexaDeskSingleInstance`
  (y comprueba `BloomSingleInstance` para no convivir con Bloom), y abre cuatro
  ventanas webview: `main` (isla, `index.html` → `src/App.tsx`), `dock`
  (`dock.html` → `src/Dock.tsx`), `overlay` (`overlay.html` → `src/Overlay.tsx`)
  y `settings` (`settings.html` → `src/Settings.tsx`).
- `src-tauri/src/commands.rs` — superficie IPC (`#[tauri::command]`), registrada
  en `generate_handler!` de `main.rs`.
- `src-tauri/src/services.rs` — hooks Win32 y tareas de larga vida: hook de
  teclado, miniaturas, visualizador de audio, AppBars, ocultar/mostrar barra.
- `src-tauri/src/utils.rs` — lectura/escritura de ajustes, marcador de
  restauración de la barra (`taskbar_hidden.flag`) y `config_dir()`.
- `src-tauri/src/vexa/` — módulo nuevo de Vexa (ver abajo).

## Cómo oculta y restaura la barra de Windows

1. `init_dock` (en `commands.rs`) muestra el dock, registra su AppBar y llama a
   `set_taskbar_visibility(false, false)` (en `utils.rs`), que fuerza auto-ocultar
   la barra primaria (`Shell_TrayWnd`) y las secundarias (`Shell_SecondaryTrayWnd`)
   con `SHAppBarMessage(ABM_SETSTATE)` + `ShowWindow(SW_HIDE)`.
2. Antes de ocultar se escribe `%APPDATA%/vexadesk/taskbar_hidden.flag` con el
   estado original (`abstate=...`).
3. Rutas de salida normales (menú de la bandeja, `quit_bloom`/`restart_bloom`,
   evento `Exit`) llaman a `set_taskbar_visibility(true, true)` y desregistran
   las AppBars.
4. Si el proceso muere de golpe: al arrancar, `setup` ve el marcador y llama a
   `restore_taskbar_after_crash()`. El Core además ejecuta
   `VexaDesk.exe --restore-taskbar` cuando VexaDesk sale o muere.
5. `VexaDesk.exe --restore-taskbar` corre `utils::restore_taskbar_cli()` antes
   de crear ventanas y termina. `Ctrl+Alt+Shift+T` (RegisterHotKey) ejecuta lo
   mismo y sale.

## Ajustes

- `%APPDATA%/vexadesk/settings.json`, objeto plano de claves `bloom-*` con
  valores siempre en texto. `utils::config_dir()` reemplaza a
  `app_config_dir()` en todo el código.
- `src/hooks/useSettingsSync.ts` escucha `settings-changed` y
  `settings-external-changed`.
- Si no hay `settings.json`/`pinned_apps.json` en `%APPDATA%/vexadesk/` y sí en
  `%APPDATA%/bloom/`, se copian al arrancar (`import_from_bloom_if_needed`).

## Módulo Vexa (`src-tauri/src/vexa/`)

- `token.rs` — obtiene el token de escritorio: variable `VEXA_DESK_TOKEN` (la
  pasa el Core) o `desk.token` de la carpeta de datos del Core
  (`--data-dir`, `VEXA_DATA_DIR`, `%APPDATA%/Vexa`) descifrado con DPAPI
  (`CryptUnprotectData`). El token nunca sale de Rust.
- `client.rs` — hilo "vexa-connector". Conexión bloqueante con `tungstenite` a
  `ws://127.0.0.1:47802/desk?token=...` (solo loopback), mensaje inicial
  `desk.hello`, reconexión con espera creciente (1 s → 30 s). Sin token queda en
  estado `unavailable` y no reintenta.
- Mensajes entrantes: `context.changed`, `agent.event`, `calendar.state`,
  `alert`, `state.update`. Se guardan en `VEXA_STATE` (instantáneas, sin token)
  y se emiten al frontend como `vexa-state`, `vexa-context`,
  `vexa-agent-event`, `vexa-calendar`, `vexa-alert`.
- Comandos IPC: `vexa_get_state`, `vexa_calendar_add`, `vexa_pomodoro_event`,
  `vexa_confirm_alert`. Los salientes (`calendar.add`, `pomodoro.event`) van por
  un canal mpsc que el hilo del WebSocket drena.
- `src/hooks/useVexa.ts` — espejo en el frontend.

## Frontend Vexa

- `src/dock/boardApps.ts` — lógica pura de F4 (`resolveDockApps`), probada en
  `scripts/boardApps.test.ts`. `Dock.tsx` la usa para mostrar las apps de la
  botonera y agrupar el resto en "Otras ventanas".
- `src/components/VexaPanels.tsx` — panel de agentes, sección de calendario y
  banner de alertas. `App.tsx` agrega el modo `agents`, la sección de calendario
  dentro del modo calendario y el aviso de alertas.
- `src/locales.ts` — cadenas nuevas en es/en (Bloom 3.9.2 no trae catálogo de
  idiomas; las cadenas originales siguen en inglés).
- `src/theme.ts` no se toca: el acento del modo se aplica con la variable CSS
  `--bloom-accent` solo mientras `bloom-vexa-accent-follow-mode` está activo.
