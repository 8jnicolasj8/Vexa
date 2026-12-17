# VexaDesk

Capa de escritorio de Vexa en WPF (.NET 10), proceso aparte que lanza el Core de Vexa Studio:

- **Buscador rápido (D1)**: atajo global (`Ctrl+Alt+Space` por defecto), favoritos fijados en `config.desk.launcher`, índice del menú Inicio + `shell:AppsFolder` en memoria y `ShellExecute`/traer al frente.
- **Isla dinámica (D2)**: 144×36 colapsada y 340×210 expandida; módulos Reproduciendo, Agentes de IA (avisos `vexa notify` + detección de respaldo marcada «estimado»), Pomodoro, Calendario y Alertas, con cola de prioridad.
- **Barra propia (D3)**: AppBar en el monitor principal, oculta la barra nativa solo del principal, apps según `context.changed`, botón Inicio, botón central (red/mezclador/resumen), «Otras ventanas», reloj y Bandeja. Restaura la barra nativa al cerrar, al morir el proceso (lo hace también el Core) y con `Ctrl+Alt+Shift+T` o `VexaStudio.exe --restore-taskbar`.

Se conecta por `ws://127.0.0.1:47802/desk` con el token que el Core le pasa por la variable de entorno `VEXA_DESK_TOKEN`; no guarda secretos propios. Los tokens visuales se generan desde `shared/design/tokens.json` (`shared/design/generated/VexaTheme.xaml`).

```bash
dotnet build VexaDesk/VexaDesk.csproj
dotnet test VexaDesk/tests/VexaDesk.Tests/VexaDesk.Tests.csproj
dotnet publish VexaDesk/VexaDesk.csproj -c Release -r win-x64 --self-contained true -o VexaDesk/bin/publish
```

Estado de pruebas: ver `reports/p3-p5-2026-12-17.md`. Las funciones de interfaz no se probaron en hardware en esta sesión (sin sesión gráfica interactiva); se marcan como ⚠ hasta la prueba del usuario.
