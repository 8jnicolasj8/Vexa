# Third-Party Software Notices and Licenses

## Licencia del proyecto

Todo el monorepo Vexa (Core, Vexa Studio, VexaDeck, VexaDesk, la landing y la documentación) se distribuye bajo **GNU General Public License v3.0** (`GPL-3.0-only`). Ver `LICENSE` en la raíz y en `Vexa-Studio/`, `VexaDeck/`, `VexaDesk/` y `Vexa-Landing/`.

VexaDeck usa las siguientes bibliotecas y componentes de terceros:

---

## 1. LibreHardwareMonitorLib
- **License**: Mozilla Public License 2.0 (MPL-2.0)
- **Source**: https://github.com/LibreHardwareMonitor/LibreHardwareMonitor
- **Usage**: Hardware sensors, temperature, and CPU/GPU telemetry on Windows.

---

## 2. NAudio
- **License**: Microsoft Public License (Ms-PL) / MIT License
- **Source**: https://github.com/naudio/NAudio
- **Usage**: WASAPI audio endpoint enumeration, master volume, and mute callbacks.

---

## 3. QRCoder
- **License**: MIT License
- **Source**: https://github.com/codebude/QRCoder
- **Usage**: Generating one-time QR codes for mobile client pairing.

---

## 4. Microsoft.Web.WebView2
- **License**: Microsoft Software License Terms
- **Source**: https://www.nuget.org/packages/Microsoft.Web.WebView2/
- **Usage**: Desktop embedding of the local administration panel.

---

## 5. React & React DOM
- **License**: MIT License
- **Source**: https://github.com/facebook/react
- **Usage**: Web user interface components.

---

## 6. Tailwind CSS
- **License**: MIT License
- **Source**: https://github.com/tailwindlabs/tailwindcss
- **Usage**: Utility-first styling for the mobile web PWA.

---

## 7. Lucide React
- **License**: ISC License
- **Source**: https://github.com/lucide-icons/lucide
- **Usage**: Vector icon set for mobile deck buttons and telemetry slots.

---

## 8. Framer Motion
- **License**: MIT License
- **Source**: https://github.com/framer/motion
- **Usage**: Profile zoom transitions and layout animations.

---

## 9. Zustand
- **License**: MIT License
- **Source**: https://github.com/pmndrs/zustand
- **Usage**: State management for client telemetry, profiles, and actions.

---

# VexaDesk (fork de Bloom)

VexaDesk (carpeta `VexaDesk/`) está basado en **Bloom v3.9.2**, publicado bajo
**GPL-3.0-only** — https://github.com/little-systems/bloom — y se distribuye bajo
la misma licencia que el resto de Vexa.

- **Licencia**: GNU General Public License v3.0 (GPL-3.0-only)
- **Uso**: base completa de VexaDesk (isla, dock/barra propia, overlay y ajustes).
- **Cumplimiento**: `VexaDesk/LICENSE` y los avisos de copyright de los archivos
  de Bloom se conservan intactos; `VexaDesk/UPSTREAM.md` lista los cambios.
  Cualquier redistribución de `VexaDesk.exe` debe ir acompañada del código
  fuente bajo GPL-3.0 (https://github.com/8jnicolasj8/Vexa).

## Dependencias nuevas de VexaDesk (compatibles con GPL-3.0)

| Componente | Licencia | Uso |
| --- | --- | --- |
| `tungstenite` 0.26 | MIT OR Apache-2.0 | Cliente WebSocket local hacia el Core (solo `127.0.0.1`). |
| `windows` 0.61 (feature `Win32_Security_Cryptography`) | MIT OR Apache-2.0 | `CryptUnprotectData` para leer `desk.token` con DPAPI. |
| `windows` 0.61 (feature `Win32_UI_Input_KeyboardAndMouse`, ya existente) | MIT OR Apache-2.0 | `RegisterHotKey` para `Ctrl+Alt+Shift+T`. |

Las demás dependencias de VexaDesk son las mismas que las de Bloom y figuren en
`VexaDesk/Cargo.lock` y `VexaDesk/bun.lock`.
