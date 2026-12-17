# Estado actual del repositorio

Foto del 2026-12-05, al cerrar la migración del `shared/docs/PLAN-V1.md` (blueprint v1.0).
La versión publicable es **2.0.0**.

## Qué existe y funciona

| Pieza | Estado | Dónde |
|---|---|---|
| Core | .NET 10 LTS, Kestrel + WebSockets, bandeja nativa (CsWin32), sensores, audio, SMTC, alertas | `Vexa-Studio/src/VexaDeck.Server` |
| Studio | Proceso `--studio` con ventana WebView2; UI React + Vite servida en `/studio/` | `Vexa-Studio/studio-web/`, `server/.../Studio` |
| Protocolo | v3 sobre el canal firmado v2 (HKDF + HMAC + contador); vectores compartidos | `shared/protocol/`, `shared/docs/PROTOCOLO.md` |
| Config | v3 con Modos, widgets y botoneras; migración v2→v3 con backup | `ConfigService`, `ConfigMigrator` |
| App Android | Nativa (Kotlin + Compose): Principal con widgets, Botonera, Modos, utilidades y alertas | `VexaDeck/` |
| PWA | Congelada: sólo arreglos de seguridad, usa el endpoint v1 | `VexaDeck/legacy-pwa/` |
| Instalador | Inno Setup 6 + `.zip` portable; publica `VexaStudio.exe` sobre `net10.0` | `Vexa-Studio/installer/` |
| Landing | Astro 5 con «Obsidiana + Brasa», español e inglés | `Vexa-Landing/` |
| Documentación | Arquitectura, protocolo, pruebas, rendimiento, decisiones, Android, API de Studio | `shared/docs/` |

## Qué cumple el blueprint

- Nombre único **VexaDeck** y arranque `VexaStudio.exe` con `--background` / `--studio`.
- Core sin WinForms/WebView2; Studio en proceso aparte que termina al cerrar la ventana.
- .NET 10 LTS, ajustes de GC/consola y medición en `shared/docs/RENDIMIENTO.md`.
- App Android nativa, solo horizontal, inmersiva, con pager de dos páginas y Atrás coherente.
- Modos con plantillas semilla y migración de perfiles antiguos.
- Botonera con auto-switch por app, faders verticales, carpetas y barra de telemetría.
- Widget Reproduciendo vía SMTC (sin cuentas ni Premium) más el catálogo de widgets.
- Studio con diseñador de Home, botoneras, apps, telemetría/alertas, dispositivos y sistema.
- Sistema visual «Obsidiana + Brasa» con tokens generados a CSS y Compose.
- Sin servicios propietarios en Android; Geist y Phosphor con licencias registradas.
- Cero llamadas a internet salvo ADB opt-in (la descarga) y la conexión a la PC.

## Qué falta o queda pendiente

- **M8 (varias PCs y USB en la app nativa)**: el cliente nativo conecta una PC a la vez;
  el cambio multi-PC y el reverse de ADB quedan para la próxima iteración (el Core y el
  emparejamiento ya los soportan).
- **Pruebas en hardware real**: instalar el APK y el Setup en una máquina/dispositivo y
  correr la lista de `shared/docs/PRUEBAS.md`. En este entorno sólo se verificó la compilación y
  los vectores del protocolo.
- **Tests de capturas** Android/Studio (Paparazzi/Roborazzi) y Baseline Profiles.
- **Mediciones de Android** (fotogramas, memoria) y de latencia toque→acción.
- `VexaDeck/mobile/` (shell Expo) queda en el repositorio como referencia histórica; ya no es el
  camino de compilación del APK.

## Identidad visual

«Obsidiana + Brasa» vive en `shared/design/tokens.json` y se genera a
`Vexa-Studio/studio-web/src/styles/tokens.css` y `VexaDeck/.../ui/theme/Tokens.kt` con
`shared/design/generate-tokens.mjs`.
