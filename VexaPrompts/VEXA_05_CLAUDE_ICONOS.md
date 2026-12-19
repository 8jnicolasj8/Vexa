# Tarea para Claude — iconos e imagen de Ajustes de VexaDesk

Contexto: VexaDesk es el shell de escritorio de Vexa (Tauri v2 + React, fork de Bloom, GPL-3.0). La marca Vexa usa la grilla 3×3 de cuadrados redondeados en Brasa `#FF7A3D` y Obsidiana `#14161B` / `#252932`, con Menta `#3DDBC4` como variante. La tipografía de la marca es Geist.

## Qué hay que crear

1. **Icono de Ajustes** (`VexaDesk/public/vexadesk-settings.png`, 512×512, PNG con transparencia)
   - Reemplaza el botón de Ajustes del dock (ahora un engranaje genérico).
   - Debe verse a 36×36 px sobre fondo oscuro semitransparente.
   - Propuesta: engranaje en Brasa sobre una teja redondeada Obsidiana, con la grilla 3×3 de Vexa en el centro. Sin texto.

2. **Iconos propios del botón Inicio** (PNG con transparencia, 512×512, se muestran a 28–32 px)
   - `VexaDesk/public/vexadesk.png`: grilla 3×3 Brasa/Obsidiana (icono por defecto).
   - `VexaDesk/public/vexa-ember.png`: variante Brasa encendida (naranjas cálidos).
   - `VexaDesk/public/vexa-obsidian.png`: variante Obsidiana con el centro Brasa.
   - `VexaDesk/public/vexa-mint.png`: variante Menta `#3DDBC4` sobre Obsidiana.
   - No usar ningún icono, forma o color de Bloom (las calcomanías redondas con ojos son de Bloom y deben desaparecer).
   - Conservar las claves existentes en `VexaDesk/src/Dock.tsx` (`resolveStartIcon`) y `VexaDesk/src/settings/DockTab.tsx` (`START_ICON_PRESETS`).

3. **Icono de la app** (`VexaDesk/src-tauri/icons/`): reemplazar el icono heredado de Bloom por la grilla Vexa (fondo Obsidiana redondeado). Tamaños: `32x32.png`, `64x64.png`, `128x128.png`, `128x128@2x.png`, `256x256.png`, `512x512.png`, `1024x1024.png`, `icon.png`, `icon.ico` (16/24/32/48/64/128/256), `Square*Logo.png`, `StoreLogo.png`. El ícono de la bandeja usa `app.default_window_icon()`, así que basta con reemplazar el set.

## Reglas

- Estilo limpio, plano o con brillo suave; sin sombras exteriores pesadas. Debe leerse bien en Windows 11 con tema oscuro.
- Mantener los archivos en las rutas indicadas; no cambiar nombres de claves ni de assets.
- Registrar en `THIRD-PARTY-NOTICES.md` solo si se usa algún artefacto de terceros (no debería hacer falta).
- Verificar que `bun run build` en `VexaDesk/` siga pasando y que las imágenes abran bien desde `VexaDesk/public/`.
