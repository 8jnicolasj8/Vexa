# Capturas para marketing — VexaDeck 2.0.0

> Lista de material visual a producir. **No es una captura de lo que hay hoy**: es el
> plan exacto para sacarlas cuando la pasada de `shared/docs/PRUEBAS.md` esté hecha.
> Regla: no se publica una captura de algo que no esté ✅ en `shared/docs/FUNCIONES.md`.

## Antes de empezar

1. Correr `shared/docs/PRUEBAS.md` completo en hardware real y anotar la fecha.
2. Correr `Vexa-Studio/tools/context-selftest.ps1` con el teléfono conectado.
3. Config de demo: modos **Normal**, **Gaming**, **Creación**; botoneras **Global**,
   **Código** y **Juegos**; `appMap`: `chrome.exe → Global`, `code.exe → Código`,
   `notepad.exe → Juegos` (sustituto de un juego).
4. Nombre de PC neutro: **PC-GAMER** (o el que se acuerde), color `#FF7A3D`.
5. Nada de cuentas, avisos del sistema, notificaciones ni ventanas ajenas en el encuadre.
6. Música: solo carátulas **propias o neutras**; nunca obras con derechos.

Convenciones:

- Celular: captura nativa **PNG**, **horizontal**, sin recortes ni marcos, resolución
  nativa del dispositivo (mínimo 1920×1080; ideal 2400×1080). Misma sesión de luz para
  toda la serie.
- PC: ventana de **Studio a 1180×760** con escala de Windows al **100 %**. Captura del
  rectángulo de la ventana, sin escritorio alrededor.
- Nombres exactos de archivo, en `Vexa-Landing/marketing/footage/`.

---

## Celular

| Archivo | Cómo dejar la app | Resolución | Qué debe verse |
|---|---|---|---|
| `cel_home_normal.png` | Modo **Normal**, app activa `chrome.exe`, botonera Global | 2400×1080 | Widget Reproduciendo con carátula propia, Reloj, Mixer y App activa; acento brasa; barra de telemetría con 6 métricas. |
| `cel_home_gaming.png` | Modo **Gaming**, `notepad.exe` en primer plano (asignado a Juegos) | 2400×1080 | Telemetría segmentada (GPU/CPU), Reproduciendo, Mixer, Salida de audio, App activa y Teclas rápidas; acento violeta. |
| `cel_home_creacion.png` | Modo **Creación**, `code.exe` activo | 2400×1080 | Reproduciendo, Teclas rápidas, Temporizador en 25:00 y Telemetría suave; acento verde agua. |
| `cel_deck_normal.png` | Botonera **Global**, página Principal | 2400×1080 | Grilla 4×3 con botones de acción, un toggle de micrófono y un fader de volumen. |
| `cel_deck_gaming.png` | Botonera **Juegos**, página Principal | 2400×1080 | Botones de juego, carpeta y fader vertical; se ve el nombre de la botonera. |
| `cel_deck_creacion.png` | Botonera **Código**, página Principal | 2400×1080 | Atajos de edición y carpeta abierta como ejemplo de páginas. |
| `cel_telemetria_alerta.png` | Modo **Gaming**; provocar `cpu.temp > 85` con `POST /api/admin/alert/test` | 2400×1080 | Banner de alerta crítica arriba, con texto de la regla; barra de telemetría en rojo. |
| `cel_utilidades_portapapeles.png` | Abrir **Utilidades** desde la barra superior | 2400×1080 | Campo de envío, botón Pegar en la PC e historial con 3–4 textos de ejemplo neutros. |
| `cel_modos_selector.png` | Abrir el selector de modos | 2400×1080 | Los tres modos con su acento e ícono; el activo marcado. |
| `cel_emparejamiento_qr.png` | Studio → Dispositivos → Emparejar Android | 2400×1080 | QR grande y texto de un solo uso; sin datos personales visibles. |
| `cel_mis_pcs.png` | Ajustes → **PCs emparejadas** con dos equipos guardados | 2400×1080 | Lista con nombre, IP y punto de estado. **Omitir** si la app solo llega a una PC. |
| `cel_oled.png` | Modo con `screen.oled = true` | 2400×1080 | Fondo negro puro, widgets sin grilla de puntos; misma pantalla que Normal para comparar. |

## PC (Studio 1180×760)

| Archivo | Cómo dejar Studio | Qué debe verse |
|---|---|---|
| `pc_inicio.png` | Sección **Inicio** | Resumen: PC, versión, modo activo y estado de conexión. |
| `pc_dispositivos.png` | **Dispositivos** con un celular emparejado | Fila del dispositivo con versión, caps y botón de revocar/emparejar. |
| `pc_modos.png` | **Modos**, modo Creación seleccionado | Los tres modos, acento, botonera por defecto y barra de telemetría. |
| `pc_pantalla.png` | **Pantalla**, widget Reproduciendo seleccionado | Grilla 12×6, widget seleccionado con sus opciones a la derecha y la vista previa del celular. |
| `pc_botoneras.png` | **Botoneras**, botonera Código, página Principal | Grilla 4×3, inspector de un botón y selector «Modo asignado» visible. |
| `pc_apps.png` | **Apps** con `chrome.exe`, `code.exe` y `notepad.exe` | Tabla app → botonera → modo, indicador «Contexto actual» y ningún duplicado. |
| `pc_telemetria.png` | **Telemetría** con una alerta de CPU seleccionada | Métricas en vivo, umbral y vista previa de la alerta. |
| `pc_sistema.png` | **Sistema** | `autoSwitch` activo, fallback `keepMode`, «Registrar contexto» y ruta de la traza. |
| `pc_bandeja_menu.png` | Clic derecho en el ícono de la bandeja | Menú con «Abrir Vexa Studio», «Abrir carpeta de datos» y «Salir». |
| `pc_instalador.png` | Ejecutar `VexaDeck-Setup-2.0.0.exe` sin avanzar | Primera pantalla del instalador con el nombre y la versión correctos. |

## Clips de pantalla (celular, ≤ 10 s, sin audio)

Grabar en el mismo dispositivo y recorte que las capturas; 60 fps si se puede.

| Archivo | Secuencia |
|---|---|
| `clip_contexto_alt_tab.mp4` | Con el celular en la mano y la PC a la vista: `chrome.exe` → Alt-Tab a `code.exe` → modo Creación + botonera Código en una sola transición → Alt-Tab a `notepad.exe` → Gaming + Juegos. Dejar 1 s quieto al final de cada cambio. |
| `clip_cambio_modo.mp4` | Tocar **Gaming** en el selector: el modo espera el `context.changed` y entra con la transición de revelado; sin parpadeo de botonera. |
| `clip_musica.mp4` | Reproduciendo con carátula propia: avanzar 3 s de progreso, tocar pausa, siguiente y volumen del mixer. |
| `clip_swipe.mp4` | Deslizar de Principal a Botonera y volver, dos veces, mostrando que el fondo y el acento se mantienen. |
| `clip_alerta.mp4` | Provocar la alerta crítica de CPU: entra el banner, se toca para descartar y la telemetría vuelve a la normalidad. |

## Checklist de aceptación

- [ ] Cada archivo existe en `Vexa-Landing/marketing/footage/` con el nombre exacto de esta lista.
- [ ] Ninguna captura muestra una función en estado ⚠ o ❌ de `shared/docs/FUNCIONES.md`.
- [ ] Sin datos personales: ni nombres reales de PC, ni IPs públicas, ni rutas de usuario.
- [ ] Sin obras con derechos en carátulas ni en la música de los clips.
- [ ] Las tres capturas de home usan la misma sesión de luz y el mismo encuadre.
- [ ] `cel_mis_pcs.png` solo existe si la app permite cambiar de PC activa.
