# VexaDesk

Compañero de escritorio para Windows: isla superior, dock/barra propia y panel
de ajustes. Es un fork de **Bloom** (GPL-3.0) y se conecta a **Vexa Studio** por
un WebSocket local.

**VexaDesk está basado en Bloom (GPL-3.0):** https://github.com/little-systems/bloom

- Licencia: GPL-3.0 (`LICENSE`). Cambios de Vexa: ver [`UPSTREAM.md`](UPSTREAM.md).
- Código fuente: https://github.com/8jnicolasj8/Vexa
- Tecnología: Tauri v2 + Rust + React 19 + TypeScript + Bun (heredada de Bloom).

## Lo que agrega Vexa

1. El dock sigue a la botonera activa del celular (`context.taskbar.apps`). Las
   demás ventanas quedan en "Otras ventanas". Si no hay conexión, vuelve a los
   anclados de Bloom sin tocar `pinned_apps.json`.
2. Panel de Agentes de IA en la isla (`VexaStudio.exe notify` y eventos
   `agent.event`), con marca visual para los avisos estimados.
3. Próximos eventos y alta de eventos de Google Calendar dentro del panel de
   calendario (vía el Core). Estado `reauth` muestra "Reconectar".
4. Alertas del Core en la isla; las críticas quedan hasta "Entendido".
5. Al terminar el pomodoro se envía `pomodoro.event` al Core.
6. `VexaDesk.exe --restore-taskbar` y el atajo de emergencia `Ctrl+Alt+Shift+T`
   restauran la barra de Windows y cierran VexaDesk.

Sin Vexa Studio (o sin token) VexaDesk se comporta como Bloom.

## Diferencias de comportamiento respecto de Bloom

- Clima desactivado por defecto (aviso al activarlo).
- Auto-actualización y anuncios remotos desactivados; no hay llamadas salientes
  a servidores de Bloom ni a GitHub.
- Datos en `%APPDATA%/vexadesk/`; se importan `settings.json` y
  `pinned_apps.json` de `%APPDATA%/bloom/` si faltan.
- No arranca si Bloom está corriendo (avisa y sale).
- Sin actualización automática: esperá avisos de SmartScreen/Defender al
  distribuir el binario sin firma.

## Desarrollo

```bash
bun install --frozen-lockfile
bun run build                 # tsc + vite build
bun test scripts/boardApps.test.ts
cd src-tauri
cargo check --locked
cargo clippy --locked --all-targets
cargo test --locked
```

Compilar el ejecutable (requiere Rust estable, MSVC C++ Build Tools y WebView2):

```bash
bun x tauri build --no-bundle
# salida: src-tauri/target/release/vexadesk.exe (se distribuye como VexaDesk.exe)
```

Arquitectura y puntos de extensión: [`docs/ARQUITECTURA-VEXA.md`](docs/ARQUITECTURA-VEXA.md).
Ajustes: [`SETTINGS.md`](SETTINGS.md).
