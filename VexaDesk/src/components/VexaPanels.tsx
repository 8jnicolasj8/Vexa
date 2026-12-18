// Modified for Vexa (2026-12-18).
// F5 panels: AI agents, upcoming calendar events with add form, and Core alerts.
// They only render data sent by the local Core; without Vexa they show a clear state.
import { useState } from "react";
import { invoke } from "@tauri-apps/api/core";
import { vt } from "../locales";
import {
	vexaCalendarAdd,
	type VexaAgentEvent,
	type VexaCalendarState,
	type VexaState
} from "../hooks/useVexa";

function formatTime(iso: string): string {
	try {
		return new Date(iso).toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" });
	} catch {
		return "";
	}
}

function formatDay(iso: string): string {
	try {
		return new Date(iso).toLocaleDateString([], { weekday: "short", day: "numeric", month: "short" });
	} catch {
		return "";
	}
}

export function VexaAgentsPanel({
	agents,
	connection,
	onClose
}: {
	agents: VexaAgentEvent[];
	connection: VexaState["connection"];
	onClose?: () => void;
}) {
	return (
		<div className="vexa-agents-panel" onClick={(e) => e.stopPropagation()}>
			<div className="vexa-panel-header">
				<span>{vt("agents.title")}</span>
				{onClose && (
					<button className="vexa-panel-close" onClick={onClose}>
						×
					</button>
				)}
			</div>
			{connection !== "connected" ? (
				<div className="vexa-empty">{vt("agents.offline")}</div>
			) : agents.length === 0 ? (
				<div className="vexa-empty">{vt("agents.empty")}</div>
			) : (
				<div className="vexa-agents-list">
					{agents.slice(0, 8).map((evt, i) => (
						<div key={`${evt.at}-${i}`} className={`vexa-agent-row status-${evt.status}`}>
							<span className="vexa-agent-dot" />
							<div className="vexa-agent-body">
								<div className="vexa-agent-top">
									<span className="vexa-agent-tool">{evt.tool}</span>
									<span className="vexa-agent-status">{evt.status}</span>
									{evt.estimated && (
										<span className="vexa-agent-badge-estimated">{vt("agents.estimated")}</span>
									)}
									<span className="vexa-agent-time">{formatTime(evt.at)}</span>
								</div>
								{evt.title && <div className="vexa-agent-title">{evt.title}</div>}
								{evt.message && <div className="vexa-agent-message">{evt.message}</div>}
							</div>
						</div>
					))}
				</div>
			)}
		</div>
	);
}

export function VexaCalendarSection({
	connection,
	calendar
}: {
	connection: VexaState["connection"];
	calendar: VexaCalendarState | null;
}) {
	const [open, setOpen] = useState(false);
	const [title, setTitle] = useState("");
	const [date, setDate] = useState(() => new Date().toISOString().slice(0, 10));
	const [time, setTime] = useState("09:00");
	const [duration, setDuration] = useState("60");
	const [status, setStatus] = useState("");

	const save = async () => {
		if (!title.trim()) return;
		setStatus("…");
		try {
			const start = new Date(`${date}T${time.length === 5 ? `${time}:00` : time}`).toISOString();
			const ok = await vexaCalendarAdd(title.trim(), start, Math.max(5, Number(duration) || 60));
			if (ok) {
				setTitle("");
				setOpen(false);
				setStatus("");
			} else {
				setStatus(vt("calendar.offline"));
			}
		} catch {
			setStatus(vt("calendar.offline"));
		}
	};

	const reconnect = () => {
		invoke("open_app", { appName: "VexaStudio.exe" }).catch(() => {});
	};

	if (connection !== "connected") {
		return <div className="vexa-cal-section vexa-empty">{vt("calendar.offline")}</div>;
	}

	const state = calendar?.state ?? "";
	const reauth = state === "reauth";
	const noClient = state === "no_client" || state === "mock" || state === "disconnected";
	const events = calendar?.events ?? [];

	return (
		<div className="vexa-cal-section" onClick={(e) => e.stopPropagation()}>
			<div className="vexa-cal-title">{vt("calendar.upcoming")}</div>
			{reauth ? (
				<div className="vexa-cal-warn">
					<span>{vt("calendar.reauth")}</span>
					<button onClick={reconnect}>{vt("calendar.reconnect")}</button>
				</div>
			) : noClient && !calendar?.connected ? (
				<div className="vexa-empty">{vt("calendar.noClient")}</div>
			) : events.length === 0 ? (
				<div className="vexa-empty">{vt("calendar.noEvents")}</div>
			) : (
				<div className="vexa-cal-events">
					{events.slice(0, 4).map((evt) => (
						<div key={evt.id} className="vexa-cal-event">
							<span className="vexa-cal-when">
								{formatDay(evt.start)} {formatTime(evt.start)}
							</span>
							<span className="vexa-cal-what">{evt.title}</span>
						</div>
					))}
				</div>
			)}

			{!reauth && !noClient && (
				<div className="vexa-cal-add">
					<button className="vexa-cal-add-toggle" onClick={() => setOpen((v) => !v)}>
						{open ? vt("calendar.cancel") : `+ ${vt("calendar.add")}`}
					</button>
					{open && (
						<div className="vexa-cal-form">
							<input
								placeholder={vt("calendar.title")}
								value={title}
								onChange={(e) => setTitle(e.target.value)}
							/>
							<div className="vexa-cal-form-row">
								<input type="date" value={date} onChange={(e) => setDate(e.target.value)} />
								<input type="time" value={time} onChange={(e) => setTime(e.target.value)} />
								<input
									type="number"
									min={5}
									step={5}
									title={vt("calendar.duration")}
									value={duration}
									onChange={(e) => setDuration(e.target.value)}
								/>
							</div>
							<button className="vexa-cal-save" onClick={save} disabled={!title.trim()}>
								{vt("calendar.save")}
							</button>
							{status && <span className="vexa-cal-status">{status}</span>}
						</div>
					)}
				</div>
			)}
		</div>
	);
}

export function VexaAlertBanner({
	state,
	onDismiss
}: {
	state: VexaState;
	onDismiss: () => void;
}) {
	if (!state.alert) return null;
	const severity = state.alert.severity || "warn";
	return (
		<div className={`vexa-alert-banner severity-${severity}`} onClick={(e) => e.stopPropagation()}>
			<span className="vexa-alert-text">{state.alert.text}</span>
			<button className="vexa-alert-ok" onClick={onDismiss}>
				{vt("alert.ok")}
			</button>
		</div>
	);
}
