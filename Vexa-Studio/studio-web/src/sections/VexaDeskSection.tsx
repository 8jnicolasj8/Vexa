import { useEffect, useMemo, useState } from 'react';
import { api } from '../lib/api';
import { useStudio } from '../lib/store';
import type { AppConfig, AppInfo, ContextLive, DeskConfig, DeskStatus, ProcessInfo } from '../lib/types';
import { Button, Card, Empty, Field, Label, NumberInput, SectionHeader, Select, TextInput, Toggle } from '../ui/atoms';

type TabId = 'status' | 'launcher' | 'island' | 'taskbar' | 'security';

function defaultDesk(): DeskConfig {
  return {
    enabled: false,
    launcher: { hotkey: 'Ctrl+Alt+Space', favorites: [] },
    island: {
      modules: { media: true, agents: true, pomodoro: true, calendar: false, alerts: true },
      order: ['media', 'agents', 'pomodoro', 'calendar', 'alerts'],
      hideInFullscreen: true,
    },
    pomodoro: { focusMin: 25, breakMin: 5, longBreakMin: 15, cycles: 4 },
    agents: {
      known: [
        { id: 'claude-code', name: 'Claude Code', processes: ['claude.exe'] },
        { id: 'codex', name: 'Codex', processes: ['codex.exe'] },
      ],
      fallbackDetection: true,
      idleSeconds: 20,
    },
    calendar: { provider: 'google', clientId: '', connected: false },
    taskbar: {
      enabled: false,
      showClock: true,
      central: { wifi: true, bluetooth: true, mixer: true },
      defaultApps: [],
    },
  };
}

const moduleLabels: Record<string, string> = {
  media: 'Reproduciendo',
  agents: 'Agentes de IA',
  pomodoro: 'Pomodoro',
  calendar: 'Calendario',
  alerts: 'Alertas',
};

function validateHotkey(value: string): string | null {
  const parts = value.split('+').map((part) => part.trim()).filter(Boolean);
  if (parts.length < 2) return 'Usá al menos dos teclas, por ejemplo Ctrl+Alt+Space.';
  if (!parts.some((part) => /^(ctrl|alt|shift|win)$/i.test(part))) return 'El atajo necesita Ctrl, Alt, Shift o Win.';
  return null;
}

export function VexaDeskSection() {
  const { config, update, toast, online } = useStudio();
  const [tab, setTab] = useState<TabId>('status');
  const [status, setStatus] = useState<DeskStatus | null>(null);
  const [apps, setApps] = useState<AppInfo[]>([]);
  const [windows, setWindows] = useState<ProcessInfo[]>([]);
  const [live, setLive] = useState<ContextLive | null>(null);
  const [tokenPreview, setTokenPreview] = useState('');
  const [boardId, setBoardId] = useState('');
  const [pickApp, setPickApp] = useState('');

  useEffect(() => {
    const load = () => {
      void api.deskStatus().then(setStatus).catch(() => setStatus(null));
      void api.contextLive().then(setLive).catch(() => setLive(null));
    };
    load();
    const timer = window.setInterval(load, 2000);
    return () => window.clearInterval(timer);
  }, []);

  useEffect(() => {
    void api.apps('installed').then(setApps).catch(() => setApps([]));
    void api.processes().then(setWindows).catch(() => setWindows([]));
  }, []);

  const desk = useMemo(() => ({ ...defaultDesk(), ...(config?.desk ?? {}) }), [config?.desk]);
  const boards = config?.boards ?? [];
  const currentBoardId = boardId || boards[0]?.id || '';
  const currentBoard = boards.find((item) => item.id === currentBoardId);
  const currentMode = config?.modes.find((mode) => mode.id === currentBoard?.modeId) ?? config?.modes.find((mode) => mode.id === config?.defaultModeId);

  if (!config) return null;

  const updateDesk = (mutate: (draft: DeskConfig) => void) => {
    update((draft: AppConfig) => {
      const base: DeskConfig = { ...defaultDesk(), ...(draft.desk ?? {}) };
      const next = JSON.parse(JSON.stringify(base)) as DeskConfig;
      mutate(next);
      draft.desk = next;
      return draft;
    });
  };

  const hotkeyError = validateHotkey(desk.launcher.hotkey);

  const addFavorite = (app: AppInfo) => {
    if (!app) return;
    updateDesk((draft) => {
      draft.launcher.favorites = draft.launcher.favorites ?? [];
      if (draft.launcher.favorites.some((fav) => fav.path === app.launch)) return;
      draft.launcher.favorites.push({ path: app.launch, aumid: app.aumid ?? '', name: app.name });
    });
  };

  const moveFavorite = (index: number, delta: number) => {
    updateDesk((draft) => {
      const list = draft.launcher.favorites ?? [];
      const target = index + delta;
      if (target < 0 || target >= list.length) return;
      [list[index], list[target]] = [list[target], list[index]];
    });
  };

  const taskbarApps = currentBoard?.taskbarApps?.length
    ? currentBoard.taskbarApps
    : (currentMode?.taskbarApps?.length ? currentMode.taskbarApps : desk.taskbar.defaultApps);

  const setTaskbarApps = (next: string[]) => {
    update((draft) => {
      const board = draft.boards.find((item) => item.id === currentBoardId);
      if (board) board.taskbarApps = next;
      return draft;
    });
  };

  const addTaskbarApp = (value: string) => {
    if (!value || taskbarApps.includes(value)) return;
    setTaskbarApps([...taskbarApps, value]);
  };

  const tabs: { id: TabId; label: string }[] = [
    { id: 'status', label: 'Estado' },
    { id: 'launcher', label: 'Buscador' },
    { id: 'island', label: 'Isla' },
    { id: 'taskbar', label: 'Barra de tareas' },
    { id: 'security', label: 'Seguridad' },
  ];

  return (
    <div>
      <SectionHeader title="VexaDesk" subtitle="Capa de escritorio: buscador rápido, isla dinámica y barra propia." />
      <div className="mb-4 flex flex-wrap gap-1.5">
        {tabs.map((item) => (
          <button
            key={item.id}
            type="button"
            onClick={() => setTab(item.id)}
            className="rounded-full px-3 py-1 text-[11px] font-medium"
            style={{
              background: tab === item.id ? 'var(--accent)' : 'var(--vd-surface-2)',
              color: tab === item.id ? 'var(--vd-on-accent)' : 'var(--vd-text-2)',
            }}
          >
            {item.label}
          </button>
        ))}
      </div>

      {tab === 'status' ? (
        <div className="grid gap-4 lg:grid-cols-2">
          <Card>
            <Label>Proceso</Label>
            <div className="mt-2">
              <Toggle
                checked={desk.enabled}
                label="Activar VexaDesk"
                onChange={(value) => {
                  updateDesk((draft) => { draft.enabled = value; });
                  void (value ? api.deskStart() : api.deskStop()).then(() =>
                    api.deskStatus().then(setStatus).catch(() => undefined),
                  );
                }}
              />
            </div>
            <div className="mono mt-3 space-y-1 text-[11px] text-[var(--vd-text-2)]">
              <div>
                Estado:{' '}
                <span style={{ color: status?.running ? 'var(--vd-ok)' : 'var(--vd-warn)' }}>
                  {status?.running ? 'corriendo' : 'detenido'}
                </span>
                {status?.pid ? ` · PID ${status.pid}` : ''}
              </div>
              <div>VexaDesk instalado: {status?.installed ? 'sí' : 'no'}</div>
              <div>Ventanas conectadas: {status?.clients ?? 0}</div>
              <div className="truncate">{status?.exePath}</div>
            </div>
            {status && !status.installed ? (
              <div className="mt-3 rounded-lg border border-[var(--vd-warn)]/50 p-2 text-[11px]" style={{ color: 'var(--vd-warn)' }}>
                El componente VexaDesk no está instalado. Reinstalá Vexa y marcá «VexaDesk (opcional)».
              </div>
            ) : null}
            {status?.lastError ? (
              <div className="mt-2 text-[11px]" style={{ color: 'var(--vd-danger)' }}>{status.lastError}</div>
            ) : null}
            <div className="mt-3 flex flex-wrap gap-1.5">
              <Button onClick={() => void api.deskStart().then((r) => { if (r.error) toast(r.error, 'danger'); return api.deskStatus().then(setStatus); })}>Iniciar</Button>
              <Button onClick={() => void api.deskStop().then(() => api.deskStatus().then(setStatus))}>Detener</Button>
              <Button onClick={() => void api.deskRestart().then((r) => { if (r.error) toast(r.error, 'danger'); return api.deskStatus().then(setStatus); })}>Reiniciar</Button>
            </div>
          </Card>
          <Card>
            <Label>Qué hace VexaDesk</Label>
            <ul className="mt-2 space-y-1 text-[11px] text-[var(--vd-text-2)]">
              <li>• Buscador rápido de apps con atajo global.</li>
              <li>• Isla dinámica con música, agentes de IA, pomodoro, calendario y alertas.</li>
              <li>• Barra de tareas propia con apps según la botonera activa.</li>
            </ul>
            <div className="mt-3 text-[10px] text-[var(--vd-muted)]">
              Si VexaDesk se cierra o falla, el Core restaura la barra de Windows.
            </div>
          </Card>
        </div>
      ) : null}

      {tab === 'launcher' ? (
        <div className="grid gap-4 lg:grid-cols-2">
          <Card>
            <Label>Atajo global</Label>
            <div className="mt-2">
              <Field label="Combinación" hint="Por defecto Ctrl+Alt+Space.">
                <TextInput value={desk.launcher.hotkey} onChange={(value) => updateDesk((draft) => { draft.launcher.hotkey = value; })} mono />
              </Field>
              {hotkeyError ? <div className="mt-1 text-[10px]" style={{ color: 'var(--vd-danger)' }}>{hotkeyError}</div> : null}
            </div>
          </Card>
          <Card>
            <Label>Favoritos fijados</Label>
            <p className="mt-1 text-[11px] text-[var(--vd-muted)]">Aparecen al abrir el buscador sin texto escrito.</p>
            <div className="mt-2 flex gap-2">
              <Select
                value={pickApp}
                onChange={setPickApp}
                options={[{ value: '', label: 'Elegí una app instalada…' }, ...apps.map((app) => ({ value: app.launch, label: app.name }))]}
              />
              <Button onClick={() => { const app = apps.find((item) => item.launch === pickApp); if (app) addFavorite(app); }}>Agregar</Button>
            </div>
            <div className="mt-3 space-y-1">
              {(desk.launcher.favorites ?? []).length === 0 ? <Empty text="Sin favoritos todavía." /> : null}
              {(desk.launcher.favorites ?? []).map((fav, index) => (
                <div key={`${fav.path}-${index}`} className="flex items-center gap-2 rounded-lg border border-[var(--vd-hairline)] px-2 py-1.5 text-[11px]">
                  <span className="min-w-0 flex-1 truncate">{fav.name}</span>
                  <button type="button" onClick={() => moveFavorite(index, -1)} title="Subir">↑</button>
                  <button type="button" onClick={() => moveFavorite(index, 1)} title="Bajar">↓</button>
                  <button
                    type="button"
                    onClick={() => updateDesk((draft) => { draft.launcher.favorites = (draft.launcher.favorites ?? []).filter((_, i) => i !== index); })}
                    style={{ color: 'var(--vd-danger)' }}
                  >
                    Quitar
                  </button>
                </div>
              ))}
            </div>
          </Card>
        </div>
      ) : null}

      {tab === 'island' ? (
        <div className="grid gap-4 lg:grid-cols-2">
          <Card>
            <Label>Módulos de la isla</Label>
            <div className="mt-2 space-y-2">
              {(desk.island.order ?? []).map((key, index) => (
                <div key={key} className="flex items-center gap-2">
                  <div className="flex-1">
                    <Toggle
                      checked={Boolean((desk.island.modules as unknown as Record<string, boolean>)[key])}
                      label={moduleLabels[key] ?? key}
                      onChange={(value) =>
                        updateDesk((draft) => {
                          (draft.island.modules as unknown as Record<string, boolean>)[key] = value;
                        })
                      }
                    />
                  </div>
                  <button
                    type="button"
                    onClick={() =>
                      updateDesk((draft) => {
                        const order = draft.island.order;
                        if (index === 0) return;
                        [order[index - 1], order[index]] = [order[index], order[index - 1]];
                      })
                    }
                  >
                    ↑
                  </button>
                  <button
                    type="button"
                    onClick={() =>
                      updateDesk((draft) => {
                        const order = draft.island.order;
                        if (index >= order.length - 1) return;
                        [order[index + 1], order[index]] = [order[index], order[index + 1]];
                      })
                    }
                  >
                    ↓
                  </button>
                </div>
              ))}
            </div>
            <div className="mt-3 border-t border-[var(--vd-hairline)] pt-3">
              <Toggle
                checked={desk.island.hideInFullscreen}
                label="Ocultar en pantalla completa"
                onChange={(value) => updateDesk((draft) => { draft.island.hideInFullscreen = value; })}
              />
            </div>
          </Card>

          <Card>
            <Label>Pomodoro</Label>
            <div className="mt-2 grid grid-cols-2 gap-3">
              <Field label="Foco (min)"><NumberInput value={desk.pomodoro.focusMin} min={1} max={180} onChange={(value) => updateDesk((draft) => { draft.pomodoro.focusMin = value; })} /></Field>
              <Field label="Descanso (min)"><NumberInput value={desk.pomodoro.breakMin} min={1} max={60} onChange={(value) => updateDesk((draft) => { draft.pomodoro.breakMin = value; })} /></Field>
              <Field label="Descanso largo (min)"><NumberInput value={desk.pomodoro.longBreakMin} min={1} max={120} onChange={(value) => updateDesk((draft) => { draft.pomodoro.longBreakMin = value; })} /></Field>
              <Field label="Ciclos"><NumberInput value={desk.pomodoro.cycles} min={1} max={12} onChange={(value) => updateDesk((draft) => { draft.pomodoro.cycles = value; })} /></Field>
            </div>
            <div className="mt-4 border-t border-[var(--vd-hairline)] pt-3">
              <Label>Agentes de IA</Label>
              <div className="mt-2 space-y-1">
                {(desk.agents.known ?? []).map((agent, index) => (
                  <div key={agent.id || index} className="flex items-center gap-2 text-[11px]">
                    <span className="w-28 truncate">{agent.name}</span>
                    <TextInput
                      mono
                      value={(agent.processes ?? []).join(', ')}
                      onChange={(value) =>
                        updateDesk((draft) => {
                          draft.agents.known[index].processes = value.split(',').map((item) => item.trim()).filter(Boolean);
                        })
                      }
                    />
                  </div>
                ))}
              </div>
              <div className="mt-2">
                <Toggle
                  checked={desk.agents.fallbackDetection}
                  label="Detección de respaldo por procesos"
                  onChange={(value) => updateDesk((draft) => { draft.agents.fallbackDetection = value; })}
                />
              </div>
              <div className="mt-2 flex items-end gap-2">
                <div className="w-36">
                  <Field label="Inactividad (s)">
                    <NumberInput value={desk.agents.idleSeconds} min={5} max={300} onChange={(value) => updateDesk((draft) => { draft.agents.idleSeconds = value; })} />
                  </Field>
                </div>
                <Button onClick={() => void api.deskTestNotify().then(() => toast('Aviso de prueba enviado a la isla.', 'ok')).catch(() => toast('No se pudo enviar el aviso.', 'danger'))}>
                  Probar aviso
                </Button>
              </div>
              <div className="mt-1 text-[10px] text-[var(--vd-muted)]">Guía de hooks: shared/docs/agentes.md</div>
            </div>
          </Card>

          <Card className="lg:col-span-2">
            <Label>Calendario (Google)</Label>
            <div className="mt-2 grid gap-3 md:grid-cols-[1fr_auto_auto] md:items-end">
              <Field label="Client ID de Google" hint="OAuth con PKCE y redirección local http://127.0.0.1:47803/callback.">
                <TextInput mono value={desk.calendar.clientId} onChange={(value) => updateDesk((draft) => { draft.calendar.clientId = value; })} />
              </Field>
              <Button
                tone="primary"
                onClick={() => {
                  void api.deskCalendarConnect(desk.calendar.clientId)
                    .then((result) => {
                      if (!result.ok) toast(result.error ?? 'No se pudo conectar.', 'danger');
                      else toast('Se abrió el navegador para conectar Google.', 'info');
                    })
                    .catch(() => toast('No se pudo conectar con Google.', 'danger'));
                }}
              >
                {status?.calendar.state === 'reauth' ? 'Reconectar' : 'Conectar con Google'}
              </Button>
              <Button onClick={() => void api.deskCalendarDisconnect().then(() => api.deskStatus().then(setStatus))}>Desconectar</Button>
            </div>
            <div className="mono mt-2 text-[11px]">
              Estado:{' '}
              <span style={{ color: status?.calendar.connected ? 'var(--vd-ok)' : status?.calendar.state === 'reauth' ? 'var(--vd-danger)' : 'var(--vd-muted)' }}>
                {status?.calendar.state ?? 'disconnected'}
              </span>
              {status?.calendar.message ? ` · ${status.calendar.message}` : ''}
            </div>
            <p className="mt-1 text-[10px] text-[var(--vd-muted)]">
              En apps no verificadas la sesión puede vencer seguido. Si pasa, la isla muestra «Reconectar» y este botón renueva el acceso.
            </p>
          </Card>
        </div>
      ) : null}

      {tab === 'taskbar' ? (
        <div className="grid gap-4 lg:grid-cols-2">
          <Card>
            <Label>Barra propia</Label>
            <div className="mt-2 space-y-2">
              <Toggle checked={desk.taskbar.enabled} label="Activar barra propia" onChange={(value) => updateDesk((draft) => { draft.taskbar.enabled = value; })} />
              <Toggle checked={desk.taskbar.showClock} label="Mostrar reloj y fecha" onChange={(value) => updateDesk((draft) => { draft.taskbar.showClock = value; })} />
              <Toggle checked={desk.taskbar.central.wifi} label="Botón central: Wi-Fi" onChange={(value) => updateDesk((draft) => { draft.taskbar.central.wifi = value; })} />
              <Toggle checked={desk.taskbar.central.bluetooth} label="Botón central: Bluetooth" onChange={(value) => updateDesk((draft) => { draft.taskbar.central.bluetooth = value; })} />
              <Toggle checked={desk.taskbar.central.mixer} label="Botón central: mezclador" onChange={(value) => updateDesk((draft) => { draft.taskbar.central.mixer = value; })} />
            </div>
            <div className="mt-3 border-t border-[var(--vd-hairline)] pt-3">
              <Label>Apps por defecto (si la botonera y el modo no definen lista)</Label>
              <div className="mt-2 flex flex-wrap gap-1.5">
                {desk.taskbar.defaultApps.map((app, index) => (
                  <button
                    key={`${app}-${index}`}
                    type="button"
                    className="rounded-full border border-[var(--vd-hairline)] px-2 py-0.5 text-[10px]"
                    onClick={() => updateDesk((draft) => { draft.taskbar.defaultApps = draft.taskbar.defaultApps.filter((_, i) => i !== index); })}
                    title="Quitar"
                  >
                    {app} ×
                  </button>
                ))}
              </div>
              <div className="mt-2 flex gap-2">
                <TextInput mono value={pickApp.startsWith('exe:') ? '' : pickApp} onChange={(value) => setPickApp(value ? `exe:${value}` : '')} placeholder="chrome.exe" />
                <Button onClick={() => { const value = pickApp.replace(/^exe:/, '').trim(); if (value) { updateDesk((draft) => { if (!draft.taskbar.defaultApps.includes(value)) draft.taskbar.defaultApps.push(value); }); setPickApp(''); } }}>Agregar</Button>
              </div>
            </div>
          </Card>

          <Card>
            <Label>Apps de la barra según botonera</Label>
            <div className="mt-2">
              <Select
                value={currentBoardId}
                onChange={setBoardId}
                options={boards.map((board) => ({ value: board.id, label: `${board.name}${board.modeId ? ` · ${config.modes.find((m) => m.id === board.modeId)?.name ?? board.modeId}` : ''}` }))}
              />
            </div>
            <div className="mt-2 flex flex-wrap gap-1.5">
              {taskbarApps.length === 0 ? <span className="text-[10px] text-[var(--vd-muted)]">Sin apps asignadas.</span> : null}
              {taskbarApps.map((app) => (
                <button
                  key={app}
                  type="button"
                  className="rounded-full border border-[var(--vd-hairline)] px-2 py-0.5 text-[10px]"
                  title="Quitar"
                  onClick={() => setTaskbarApps(taskbarApps.filter((item) => item !== app))}
                >
                  {app} ×
                </button>
              ))}
            </div>
            <div className="mt-2 flex gap-2">
              <Select
                value={pickApp}
                onChange={setPickApp}
                options={[
                  { value: '', label: 'Elegí una app o ventana…' },
                  ...apps.map((app) => ({ value: app.launch, label: `${app.name} (instalada)` })),
                  ...windows.map((win) => ({ value: win.name, label: `${win.title || win.name} (ventana)` })),
                ]}
              />
              <Button onClick={() => { if (pickApp) { addTaskbarApp(pickApp); setPickApp(''); } }}>Agregar</Button>
            </div>
            <div className="mt-3 border-t border-[var(--vd-hairline)] pt-3 text-[11px] text-[var(--vd-text-2)]">
              <div className="label">Contexto en vivo</div>
              <div className="mono mt-1">
                app: {live?.process ?? '—'} · botonera: {(live?.devices ?? []).find((d) => d.context)?.context?.boardId ?? '—'} · modo:{' '}
                {(live?.devices ?? []).find((d) => d.context)?.context?.modeId ?? '—'}
              </div>
              <div className="mono mt-1 text-[10px] text-[var(--vd-muted)]">visibles: {taskbarApps.join(', ') || 'ninguna'}</div>
            </div>
          </Card>
        </div>
      ) : null}

      {tab === 'security' ? (
        <div className="grid gap-4 lg:grid-cols-2">
          <Card>
            <Label>Token de escritorio</Label>
            <p className="mt-1 text-[11px] text-[var(--vd-muted)]">
              Se guarda con DPAPI fuera de config.json y solo lo usa este usuario. Rotarlo desconecta a VexaDesk hasta que vuelva a leerlo.
            </p>
            <div className="mt-2 flex flex-wrap items-center gap-2">
              <Button
                tone="danger"
                onClick={() => {
                  void api.deskRotateToken()
                    .then((result) => { setTokenPreview(result.tokenPreview); toast('Token rotado.', 'ok'); })
                    .catch(() => toast('No se pudo rotar el token.', 'danger'));
                }}
              >
                Rotar token
              </Button>
              {tokenPreview ? <span className="mono text-[11px] text-[var(--vd-muted)]">{tokenPreview}</span> : null}
            </div>
            <div className="mono mt-3 text-[11px] text-[var(--vd-text-2)]">
              Última conexión: {status?.lastConnection ? new Date(status.lastConnection).toLocaleString('es-AR') : 'ninguna'}
            </div>
            <div className="mt-2 text-[10px] text-[var(--vd-muted)]">{online ? 'Core conectado' : 'Core sin conexión'}</div>
          </Card>
          <Card>
            <Label>Comando vexa notify</Label>
            <p className="mt-1 text-[11px] text-[var(--vd-muted)]">Ejemplo para herramientas de IA:</p>
            <pre className="mono mt-2 overflow-x-auto rounded-lg border border-[var(--vd-hairline)] p-2 text-[10px]">{`VexaStudio.exe notify --tool claude-code --status done --title "Listo" --message "Tarea terminada"`}</pre>
          </Card>
        </div>
      ) : null}
    </div>
  );
}
