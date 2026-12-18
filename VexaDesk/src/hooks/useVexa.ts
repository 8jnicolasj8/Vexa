// Modified for Vexa (2026-12-18).
// Frontend view of the Vexa Studio connection. The token and the WebSocket live
// only in Rust; this hook receives state snapshots through Tauri events.
import { useCallback, useEffect, useState } from "react";
import { invoke } from "@tauri-apps/api/core";
import { listen } from "@tauri-apps/api/event";

export type VexaConnection = "connected" | "connecting" | "unavailable";

export interface VexaContext {
	boardId: string;
	modeId: string;
	process: string;
	reason: string;
	pinned: boolean;
	accent: string;
	boardName: string;
	modeName: string;
	taskbarApps: string[];
}

export interface VexaAgentEvent {
	tool: string;
	status: "done" | "error" | "waiting" | "info";
	title: string;
	message: string;
	estimated: boolean;
	at: string;
}

export interface VexaAlert {
	alertId: string;
	severity: "info" | "warn" | "critical";
	metric?: string | null;
	text: string;
	value?: number | null;
	banner?: boolean;
}

export interface VexaCalendarEvent {
	id: string;
	title: string;
	start: string;
	end: string;
	location?: string | null;
}

export interface VexaCalendarState {
	state: string;
	connected: boolean;
	message?: string | null;
	lastSync?: string | null;
	events: VexaCalendarEvent[];
}

export interface VexaState {
	connection: VexaConnection;
	enabled: boolean;
	version: string;
	context: VexaContext | null;
	agents: VexaAgentEvent[];
	calendar: VexaCalendarState | null;
	alert: VexaAlert | null;
}

const EMPTY_STATE: VexaState = {
	connection: "unavailable",
	enabled: false,
	version: "",
	context: null,
	agents: [],
	calendar: null,
	alert: null
};

export async function vexaGetState(): Promise<VexaState> {
	try {
		const state = await invoke<VexaState>("vexa_get_state");
		return { ...EMPTY_STATE, ...state };
	} catch {
		return EMPTY_STATE;
	}
}

export function vexaCalendarAdd(
	title: string,
	start: string,
	durationMin: number
): Promise<boolean> {
	return invoke<boolean>("vexa_calendar_add", { title, start, durationMin }).catch(() => false);
}

export function vexaPomodoroEvent(phase: string, minutes: number): Promise<void> {
	return invoke<void>("vexa_pomodoro_event", { phase, minutes }).catch(() => {});
}

export function vexaConfirmAlert(alertId: string): Promise<void> {
	return invoke<void>("vexa_confirm_alert", { alertId }).catch(() => {});
}

export function useVexa() {
	const [state, setState] = useState<VexaState>(EMPTY_STATE);

	useEffect(() => {
		let disposed = false;
		let gotEvent = false;
		const unlisteners: Array<Promise<() => void>> = [];

		// The initial snapshot can arrive after a live event; do not overwrite it.
		vexaGetState().then((next) => {
			if (!disposed && !gotEvent) setState(next);
		});

		unlisteners.push(
			listen<VexaState>("vexa-state", (event) => {
				if (disposed) return;
				gotEvent = true;
				setState({ ...EMPTY_STATE, ...event.payload });
			})
		);
		unlisteners.push(
			listen<VexaContext>("vexa-context", (event) => {
				if (disposed) return;
				gotEvent = true;
				setState((prev) => ({
					...prev,
					context: event.payload,
					connection: "connected",
					enabled: true
				}));
			})
		);
		unlisteners.push(
			listen<VexaAgentEvent>("vexa-agent-event", (event) => {
				if (disposed) return;
				gotEvent = true;
				setState((prev) => {
					const exists = prev.agents.some(
						(a) =>
							a.at === event.payload.at &&
							a.tool === event.payload.tool &&
							a.message === event.payload.message
					);
					const agents = exists ? prev.agents : [event.payload, ...prev.agents].slice(0, 30);
					return { ...prev, agents };
				});
			})
		);
		unlisteners.push(
			listen<VexaCalendarState>("vexa-calendar", (event) => {
				if (disposed) return;
				gotEvent = true;
				setState((prev) => ({
					...prev,
					calendar: { ...event.payload, events: event.payload.events ?? [] }
				}));
			})
		);
		unlisteners.push(
			listen<VexaAlert>("vexa-alert", (event) => {
				if (disposed) return;
				gotEvent = true;
				setState((prev) => ({ ...prev, alert: event.payload }));
			})
		);

		return () => {
			disposed = true;
			unlisteners.forEach((p) => p.then((fn) => fn()).catch(() => {}));
		};
	}, []);

	const dismissAlert = useCallback(() => {
		setState((prev) => {
			if (prev.alert) vexaConfirmAlert(prev.alert.alertId);
			return { ...prev, alert: null };
		});
	}, []);

	return { ...state, dismissAlert };
}
