# Agentes de IA → VexaDesk (`vexa notify`)

Guía para que las herramientas de IA avisen a la isla cuando terminan, fallan o
esperan algo. El aviso lo recibe el Core por `POST /api/desk/notify` (loopback,
token de escritorio) y lo reenvía a VexaDesk como `agent.event`.

## Comando

```powershell
VexaStudio.exe notify --tool <id> --status <done|error|waiting|info> --title "…" --message "…"
```

- Lee el token de `%AppData%\Vexa\desk.token` (protegido con DPAPI).
- Si el Core no corre, no imprime nada y sale con código distinto de cero.
- `--data-dir <ruta>` cambia la carpeta de datos si se usa otra.

En la isla un aviso explícito se muestra normal; uno de la detección de respaldo
por CPU aparece marcado como **[estimado]**.

## Claude Code (hooks) — verificado contra la documentación de hooks

Claude Code ejecuta *hooks* de tipo comando definidos en `.claude/settings.json`
(proyecto) o `~/.claude/settings.json` (usuario). En el evento `Stop` (cuando
termina una respuesta) y `Notification` (cuando pide atención) se ejecuta el
comando con JSON por `stdin`.

```json
{
  "hooks": {
    "Stop": [
      {
        "hooks": [
          {
            "type": "command",
            "command": "C:\\Program Files\\Vexa\\VexaStudio.exe notify --tool claude-code --status done --title \"Claude Code terminó\""
          }
        ]
      }
    ],
    "Notification": [
      {
        "hooks": [
          {
            "type": "command",
            "command": "C:\\Program Files\\Vexa\\VexaStudio.exe notify --tool claude-code --status waiting --title \"Claude Code pide atención\""
          }
        ]
      }
    ]
  }
}
```

Resultado esperado: al terminar la respuesta o al pedir permiso, la isla se
expande 4 s con el aviso y el evento queda en la lista de Agentes.

## Codex CLI (notificación) — verificado contra la documentación de configuración

Codex lee `~/.codex/config.toml`. La clave `notify` recibe el programa y sus
argumentos; Codex le pasa un JSON por el último argumento. El arranque de
`VexaStudio.exe notify` ignora los argumentos extra, así que sirve directo:

```toml
notify = ["C:\\Program Files\\Vexa\\VexaStudio.exe", "notify", "--tool", "codex", "--status", "done", "--title", "Codex terminó"]
```

Resultado esperado: un aviso `codex` al completar el turno.

## Antigravity y otras herramientas

Sin soporte verificado de aviso por comando: usá la **detección de respaldo**
(Studio → VexaDesk → Isla → Agentes de IA). VexaDesk vigila los procesos
configurados (por ejemplo `antigravity.exe`) y, si su CPU cayó por debajo del
umbral durante `idleSeconds` después de haber estado activo, emite un evento
marcado como «estimado».

> Si la documentación de una herramienta cambia, el comando `notify` no cambia;
> solo cambia dónde se registra el hook.
