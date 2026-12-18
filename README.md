# Vexa 🎛️

Monorepo de Vexa: VexaDeck (botonera macro local y telemetría por LAN para Windows con app Android nativa), Vexa Studio (Core y panel de escritorio), VexaDesk (buscador rápido, isla dinámica y barra propia para Windows, en pruebas) y la landing oficial. Cero dependencias en la nube y privacidad absoluta.

![VexaDeck](shared/docs/assets/vexadeck-logo.png)

## ✨ Características principales

- **100% Local & Privado**: Sin cuentas, sin nube, sin telemetría ni analítica en internet. Todo el tráfico corre en tu red Wi-Fi local.
- **Conexión Segura (HTTPS/WSS)**: Autoridad de Certificación (CA) local propia con certificados SAN dinámicos para tus IPs locales. Emparejamiento por código QR de un solo uso.
- **App Android nativa**: Kotlin + Jetpack Compose, solo horizontal e inmersiva. Dos pantallas por deslizamiento (Principal y Botonera), emparejamiento por QR, protocolo firmado y reconexión automática. Sin WebView, sin Google Play Services.
- **Modos**: Normal, Gaming y Creación agrupan pantalla principal, botoneras por app, barra de telemetría y color de acento. El modo activo se guarda por dispositivo.
- **Pantalla Principal con widgets**: Reproduciendo (carátula, título, artista, álbum, progreso y controles), Reloj, Telemetría, Mixer, App activa, Teclas rápidas, Salida de audio, Portapapeles y Temporizador.
- **Auto-Switching por app**: Detección pasiva en tiempo real (`SetWinEventHook`) del programa enfocado en Windows (VS Code, Spotify, juegos, terminal); la botonera cambia sola.
- **Telemetría en Vivo**: LibreHardwareMonitor (carga y temperatura de CPU/GPU, memoria RAM y red) con barra minimalista de 6 métricas y alertas por umbral.
- **Acciones y Multimedia**: Atajos de teclado (`hotkey`), volumen maestro y por aplicación (WASAPI), salidas de audio, toggles sincronizados y widget **Reproduciendo vía SMTC** (Spotify de escritorio y cualquier reproductor, sin cuentas ni Premium).
- **Portapapeles Bidireccional**: Envía y recibe texto entre el celular y la PC al instante con historial de los últimos 10 elementos en memoria.
- **Scripts Seguros (.vbs)**: Ejecución de scripts locales con lista blanca estricta y protección contra path-traversal.
- **Vexa Studio**: ventana de escritorio propia (proceso separado sobre WebView2) con diseñador de pantalla principal 12×6, editor de botoneras y páginas, asignación app → botonera, telemetría y alertas, dispositivos y sistema.
- **VexaDesk (basado en Bloom, GPL-3.0)**: isla superior, dock/barra propia y ajustes heredados de [Bloom](https://github.com/little-systems/bloom) v3.9.2 (Tauri v2 + Rust + React 19), conectados a Vexa Studio por WebSocket local: el dock sigue a la botonera activa, panel de Agentes de IA, eventos de Google Calendar, alertas del Core y `pomodoro.event`. Sin Vexa Studio se comporta como Bloom. Licencia GPL-3.0, cambios en [`VexaDesk/UPSTREAM.md`](VexaDesk/UPSTREAM.md). Se instala como componente opcional. En pruebas: la paridad con Bloom y la conexión todavía no se probaron en el escritorio del usuario.

### Novedades en 2.0.0
- **App Android nativa** con Modos, widgets y barra de telemetría; reemplaza el shell Expo con WebView.
- **Vexa Studio** rediseñado, con vista previa del celular y guardado automático.
- **Core y Studio separados**: cerrar Studio libera WebView2 y deja el servidor liviano en la bandeja.
- **.NET 10 LTS** y configuración v3 con migración automática desde perfiles.
- **Reproduciendo por SMTC**: sin login de Spotify; funciona con cualquier reproductor de Windows.

El historial completo de versiones está en [`CHANGELOG.md`](CHANGELOG.md).

---

## 🚀 Instalación y Uso

### Opción 1: Instalador oficial (Recomendada)
Descargá `VexaDeck-Setup-1.1.1.exe` desde la sección de lanzamientos o compilalo con el script de empaquetado.
- Configura automáticamente la tarea programada sin UAC para arrancar con Windows.
- Crea las reglas necesarias en el Firewall de Windows para red privada.
- Te permite elegir la carpeta donde se almacenan tus datos y configuraciones.

### Opción 2: Versión Portable
Descargá y descomprimí `VexaDeck-1.1.1-portable.zip` en cualquier carpeta o pendrive. Los datos se guardan en la subcarpeta local `data/`.

### Opción 3: App Android
Descargá `VexaDeck-Android.apk` desde el release, aceptá "instalar apps de esta fuente" y escaneá el QR de **Panel → Emparejar → Android (app)**. Requiere Android 8 o superior y no necesita ningún certificado. Detalles de compilación y firma en [`docs/ANDROID.md`](shared/docs/ANDROID.md).

---

## 🛠️ Compilación desde el código fuente

### Requisitos
- Windows 10 (versión 2004+) o Windows 11
- .NET 10 SDK
- Node.js 18+ y npm
- Rust estable + MSVC C++ Build Tools + Windows SDK y Bun 1.4+ (solo para VexaDesk, Tauri v2)
- Inno Setup 6 (opcional, para compilar el instalador `.exe`)

### Pasos de compilación rápida

Ejecutá el script de build integral:
```powershell
powershell -ExecutionPolicy Bypass -File Vexa-Studio/installer/build.ps1
```

Este script compila la PWA y **Vexa Studio**, publica el servidor .NET y compila/copia **VexaDesk** (Tauri: `VexaDesk/src-tauri/target/release/vexadesk.exe` → `VexaDesk/bin/publish/VexaDesk.exe`), genera el portable `.zip`, el instalador `VexaDeck-Setup-2.0.0.exe` (con VexaDesk como componente opcional), copia el APK si existe y escribe `SHA256SUMS.txt` en `dist/`. La landing se compila aparte con `cd Vexa-Landing && npm run build` (salida en `Vexa-Landing/dist`).

VexaDesk también se compila solo (requiere Rust, Bun y MSVC):
```bash
cd VexaDesk
bun install --frozen-lockfile
bun test scripts/boardApps.test.ts
cd src-tauri && cargo test --locked
cd .. && bun x tauri build --no-bundle
```

Para la app Android hace falta JDK 17 y el Android SDK (plataforma 35):
```bash
cd VexaDeck && ./gradlew assembleRelease
# APK: VexaDeck/app/build/outputs/apk/release/app-release.apk
```

Con `VexaStudio.exe` corriendo (`--background` para solo Core, `--studio` para la ventana), Studio se abre en `http://127.0.0.1:47802/studio/` (sólo loopback).

---

## 📂 Estructura del Proyecto

```
Vexa/
├── Vexa-Studio/         # Core + Studio .NET 10 (Kestrel, WASAPI, sensores, SMTC, Tray, WebView2)
│   ├── src/VexaDeck.Server/
│   ├── tests/VexaDeck.Tests/
│   ├── studio-web/      # Vexa Studio UI (React, TypeScript, Vite, Zustand)
│   ├── installer/       # Inno Setup 6 y build.ps1
│   └── tools/           # Autotest de contexto, medición de RAM y utilidades
├── VexaDeck/            # App Android nativa (Kotlin + Jetpack Compose)
│   ├── legacy-pwa/      # PWA congelada (React, TypeScript, Vite, Tailwind)
│   └── mobile/          # Shell Expo histórico (ya no se compila)
├── VexaDesk/            # Capa de escritorio WPF (buscador, isla y barra propia; en pruebas)
├── Vexa-Landing/        # Sitio oficial (Astro + Tailwind)
│   └── marketing/       # Material de lanzamiento
└── shared/
    ├── protocol/        # Esquema v3, vectores y generador de vectores
    ├── design/          # tokens.json, fuentes, íconos y generadores CSS/Compose/XAML
    └── docs/            # Documentación técnica, plan y arquitectura
```

---

## 📖 Documentación adicional

- [English Documentation (README.en.md)](README.en.md)
- [Estado actual y plan v1 (shared/docs/ESTADO-ACTUAL.md)](shared/docs/ESTADO-ACTUAL.md)
- [Arquitectura del Sistema (shared/docs/ARQUITECTURA.md)](shared/docs/ARQUITECTURA.md)
- [Protocolo WebSocket y Seguridad (shared/docs/PROTOCOLO.md)](shared/docs/PROTOCOLO.md)
- [Política de Seguridad (SECURITY.md)](SECURITY.md)
- [Avisos de Terceros y Licencias (THIRD-PARTY-NOTICES.md)](THIRD-PARTY-NOTICES.md)
- [Guía de Contribución (CONTRIBUTING.md)](CONTRIBUTING.md)

---

## 📄 Licencia

Todo Vexa (Core, Vexa Studio, VexaDeck, VexaDesk, la landing y la documentación) está bajo la **GNU General Public License v3.0** (`GPL-3.0-only`). VexaDesk es un fork de [Bloom](https://github.com/little-systems/bloom) v3.9.2 bajo la misma licencia; los cambios y la atribución están en [`VexaDesk/UPSTREAM.md`](VexaDesk/UPSTREAM.md) y [`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md). Consultá [LICENSE](LICENSE) para el texto completo.
