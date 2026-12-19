# Upstream: Bloom

VexaDesk es un fork de **Bloom**, compañero de escritorio para Windows (GPL-3.0).

- Proyecto original: https://github.com/little-systems/bloom
- Repositorio canónico verificado el 2026-12-18: `https://github.com/little-systems/bloom`
  (el README enlazaba a `SehajveerSingh2005/bloom`; ambas URL responden con el mismo
  historial y los mismos commits. Se usó `little-systems/bloom` como remoto de subtree).
- Tag de origen: `v3.9.2` — commit `769673eea721f60c11a07b8d694f264091b73565`
- Fecha de la copia: 2026-12-18
- Comando usado para incorporar el código, sin squash, conservando el historial:

```bash
git rm -r VexaDesk
git commit -m "chore: retirar VexaDesk WPF antes de incorporar Bloom"
git subtree add --prefix=VexaDesk https://github.com/little-systems/bloom v3.9.2
```

## Licencia y atribución

- `VexaDesk/` queda bajo **GPL-3.0** (`LICENSE` intacto, avisos de copyright intactos).
- Las modificaciones de Vexa llevan la nota `Modified for Vexa (2026-12-18)` en el archivo.
- El producto se llama **VexaDesk** y declara en README, Ajustes → Acerca de y Landing:
  "VexaDesk está basado en Bloom (GPL-3.0)", con enlace al proyecto original.
- Código fuente: https://github.com/8jnicolasj8/Vexa (carpeta `VexaDesk/`).

## Cambios de Vexa (lista cerrada)

| # | Cambio | Archivos principales |
|---|---|---|
| C1 | Clima desactivado por defecto (`bloom-weather-enabled = "false"`) con aviso al activarlo | `src/App.tsx`, `src/settings/GeneralTab.tsx` |
| C2 | Auto-actualización y anuncios remotos desactivados y vaciados (sin llamadas a `github.com` ni `bloom.sehaz.space`) | `src-tauri/src/updater.rs`, `src-tauri/src/main.rs`, `src-tauri/tauri.conf.json`, `src/hooks/useAnnouncement.ts`, `src/Settings.tsx`, `src/settings/AboutTab.tsx` |
| C3 | Carpeta de datos `%APPDATA%/vexadesk/`; importación automática de `settings.json` y `pinned_apps.json` de `%APPDATA%/bloom/` si no existen | `src-tauri/src/utils.rs`, `src-tauri/src/main.rs` |
| C4 | Una sola instancia y exclusión mutua con Bloom (si Bloom corre, VexaDesk avisa y no arranca) | `src-tauri/src/main.rs` |
| C5 | Identidad VexaDesk: producto, identificador, títulos, instalador, "Acerca de", ícono provisorio | `src-tauri/tauri.conf.json`, `src-tauri/Cargo.toml`, `src-tauri/icons/`, `src/settings/AboutTab.tsx`, `index.html`, `src-tauri/src/main.rs` |
| C6 | `VexaDesk.exe --restore-taskbar` y atajo de emergencia `Ctrl+Alt+Shift+T`; supervisión desde el Core | `src-tauri/src/main.rs`, `Vexa-Studio/src/VexaDeck.Server/Services/DeskSupervisor.cs` |
| C7 | Cadenas nuevas en es y en (`src/locales.ts`); textos nuevos de Vexa | `src/locales.ts`, `src/components/VexaPanels.tsx` |
| F3 | Módulo `vexa` en Rust: WebSocket `ws://127.0.0.1:47802/desk`, token DPAPI o `VEXA_DESK_TOKEN`, reconexión, eventos | `src-tauri/src/vexa/**`, `src/hooks/useVexa.ts` |
| F4 | El dock sigue a la botonera activa y agrupa el resto en "Otras ventanas"; `pinned_apps.json` intacto | `src/dock/boardApps.ts`, `src/Dock.tsx`, `scripts/boardApps.test.ts` |
| F5 | Paneles de Agentes de IA, eventos de calendario y alertas en la isla; `pomodoro.event` al Core | `src/components/VexaPanels.tsx`, `src/App.tsx` |
| F6 | Supervisión y restauración de la barra desde el Core | `Vexa-Studio/src/VexaDeck.Server/Services/DeskSupervisor.cs` |
| F7 | Tema "Vexa" (Obsidiana + Brasa) opcional y color de acento del modo (`bloom-vexa-accent-follow-mode`) | `src/theme.ts`, `src/settings/AppearanceTab.tsx` |
| V1 | La isla queda siempre por encima de apps normales y maximizadas; solo la pantalla completa la oculta | `src-tauri/src/services.rs` |
| V2 | VexaDesk no aparece en la barra de tareas; solo la ventana de Ajustes mientras está abierta | `src-tauri/src/main.rs`, `src-tauri/src/commands.rs` |
| V3 | Botón de Inicio a la izquierda fijo, apps centradas y botón de Ajustes a la derecha | `src/Dock.tsx`, `src/Dock.css`, `src/locales.ts` |
| V4 | Iconos propios de Vexa (inicio, Ajustes y app) en lugar de los de Bloom; se conservan las claves viejas como alias | `public/vexadesk*.png`, `public/vexa-*.png`, `src-tauri/icons/`, `src/settings/DockTab.tsx`, `src/Dock.tsx` |
| V5 | Textos visibles con "Bloom" pasan a VexaDesk; se mantiene la atribución en Acerca de | `dock.html`, `settings.html`, `index.html`, `overlay.html` |

Cambios **no** hechos: F8 (buscador `Ctrl+Alt+Space`) queda opcional y no se implementó.
