# Migración al monorepo Vexa — inventario previo

Escrito antes de mover archivos (rama `migracion-vexa`, tag `pre-migracion-vexa`).
Fuente: `ESTADO-ACTUAL.md` y `git ls-files` del commit `62bd6af`.

## Estructura actual (raíz del repo = `Vexa/VexaDeck/`)

| Ruta actual | Qué contiene | Ruta destino |
|---|---|---|
| `server/VexaDeck.sln` | Solución .NET | `Vexa-Studio/Vexa-Studio.sln` |
| `server/src/VexaDeck.Server/` | Core + Studio host (`VexaDeck.exe`) | `Vexa-Studio/src/VexaDeck.Server/` |
| `server/tests/VexaDeck.Tests/` | Tests xUnit (32) | `Vexa-Studio/tests/VexaDeck.Tests/` |
| `studio-web/` | UI React/Vite del Studio | `Vexa-Studio/studio-web/` |
| `installer/` | Inno Setup (`VexaDeck.iss`) + `build.ps1` | `Vexa-Studio/installer/` |
| `tools/` | Scripts de autotest, medición y generación | `Vexa-Studio/tools/` |
| `android/` | App Android nativa (Kotlin + Compose) | `VexaDeck/` |
| `web/` | PWA congelada (v1) | `VexaDeck/legacy-pwa/` |
| `mobile/` | Shell Expo histórico (sin build activo) | `VexaDeck/mobile/` |
| `protocol/` | Esquema v3, vectores, vectores de contrato | `shared/protocol/` |
| `design/` | `tokens.json`, marca, íconos, generador | `shared/design/` |
| `docs/` | Documentación técnica | `shared/docs/` |
| `shared/actionSchemas.json` | Catálogo de acciones embebido en el Core | `shared/actionSchemas.json` |
| `website/` | Landing Astro | `Vexa-Landing/` |
| `marketing/` | Capturas, features, video | `Vexa-Landing/marketing/` |
| `netlify.toml` | Config de Netlify (se actualiza `base`) | `netlify.toml` (raíz) |
| `README.md`, `LICENSE`, `CHANGELOG.md`, `CONTRIBUTING.md`, `SECURITY.md`, `THIRD-PARTY-NOTICES.md`, `brand.json` | Raíz del repo | Raíz del repo |
| `.github/workflows/` | CI Windows, release Android, Netlify | Raíz del repo |
| `dist/` (ignorado) | Artefactos de build | Raíz del repo |

## Notas

- El repo git vive en `Vexa/VexaDeck/`; se sube la raíz del repositorio a `Vexa/` para que el monorepo tenga `.git` en la raíz.
- Los movimientos se hacen con `git mv` para conservar el historial (`git log --follow`).
- No se renombran identificadores internos (`vexadeck://`, `_vexadeck._tcp`, `applicationId app.vexadeck.android`, vectores y contadores del protocolo).
- `VexaDesk/` se crea vacío como destino de la Parte B / VexaDesk.
