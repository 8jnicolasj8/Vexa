# Sistema visual Vexa — Obsidiana + Brasa

Fuente única de tokens: `shared/design/tokens.json`. Los proyectos consumen los
archivos generados; no se escriben colores ni medidas a mano.

## Generadores

```bash
node shared/design/generate-tokens.mjs   # corre los tres
node shared/design/generate-css.mjs      # CSS  -> Vexa-Studio/studio-web/src/styles/tokens.css
node shared/design/generate-compose.mjs  # Kotlin/Compose -> VexaDeck/.../ui/theme/Tokens.kt
node shared/design/generate-xaml.mjs     # WPF  -> shared/design/generated/VexaTheme.xaml
```

## Paleta 60-30-10

| Rol | Proporción | Color | Uso |
|---|---|---|---|
| Dominante | 60 % | Obsidiana `#0B0C0F` (`bg`) | Fondos y superficies grandes |
| Secundario | 30 % | Superficie 1 `#14161B` · 2 `#1C1F26` · 3 `#252932` · Línea `#2C313B` | Tarjetas, paneles, teclas, navegación |
| Acento | 10 % | Brasa `#FF7A3D` (`accent`) | Botones primarios, enlaces, estados activos |

- **Texto (neutros):** `#EEF0F4` principal · `#A3ABBA` secundario · `#6C7482` apagado. Texto sobre acento: `#0B0C0F`.
- **Acento por modo (nunca coexisten dos):** Normal `#FF7A3D` · Gaming `#9B87FF` · Creación `#3DDBC4`.
- **Estados (solo para señalar estado del sistema, no decoración):** ok `#3DDBC4` · aviso `#FFC247` · peligro `#FF4D5E` · info `#5AA9FF`.
- **Contraste:** AA mínimo en todo texto.

## Proporción áurea (1 : 1,618)

- **Tipografía web (base 16 px):** `68 · 42 · 26 · 16 · 12`.
- **Tipografía de apps (Android y VexaDesk, base 14):** `60 · 37 · 23 · 14 · 12`.
- **Espaciado de secciones (Landing):** `96 · 59 · 37 · 23 · 14`.
- **Isla expandida:** `340 × 210` px. **Buscador:** `640 × 395` px máximo.
- **Barra:** alto `56` px, íconos `40` px, botón central `65` px que sobresale `12` px.
- El acento ocupa siempre menos del 10 % de la superficie visible de cualquier pantalla.

## Resto del sistema visual

- **Fuentes:** Geist (interfaz) y Geist Mono (cifras y etiquetas técnicas), SIL OFL, empaquetadas (sin CDN).
- **Íconos:** un solo set, Phosphor (MIT): `@phosphor-icons/react` en web; en Android y WPF se convierten a VectorDrawable / geometría XAML con los scripts de `shared/design/scripts/`.
- **Kit de UI web:** ReUI (sobre shadcn/ui) solo en pantallas web nuevas. Las pantallas existentes de Studio no se reescriben.
- **Movimiento:** Motion en web, con resortes y `prefers-reduced-motion`; en WPF animaciones propias con easing de resorte, desactivadas si el sistema reduce animaciones.
- **Formas:** radios tecla 20 · tarjeta 24 · panel 28 · píldora completa. Superficie mate, borde de 1 px y reflejo superior del 6 % de blanco; sin sombras exteriores en reposo.
