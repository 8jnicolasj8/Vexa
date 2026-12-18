// Modified for Vexa (2026-12-18).
// Pure logic for F4: the dock follows the active board's app list.
// No React, no Tauri: tested by scripts/boardApps.test.ts.

export interface DockAppLike {
	name: string;
	path: string;
	icon: string | null;
	is_running: boolean;
	is_pinned?: boolean;
	hwnd?: number;
	executable?: string;
	all_hwnds?: [number, string][];
}

export interface BoardAppsOptions<T extends DockAppLike> {
	enabled: boolean;
	followBoard: boolean;
	taskbarApps: string[] | null | undefined;
	pinnedApps: T[];
	activeApps: T[];
	healthy?: boolean; // optional flag to force pinned mode (e.g. disconnected)
}

export interface BoardAppsResult<T extends DockAppLike> {
	mode: "board" | "pinned";
	items: T[];
	otherWindows: T[];
}

function norm(value: string): string {
	return value.trim().toLowerCase().replace(/\\/g, "/");
}

function matches(app: DockAppLike, wanted: string): boolean {
	const w = norm(wanted);
	if (!w) return false;
	if (norm(app.path) === w) return true;
	if (app.executable && norm(app.executable) === w) return true;
	if (app.name && norm(app.name) === w) return true;
	// A path entry may omit ".exe" or the full folder.
	const appPath = norm(app.path);
	const exe = app.executable ? norm(app.executable) : "";
	const file = appPath.split("/").pop() || "";
	return (
		!!w &&
		(w === appPath ||
			(w === file && file.length > 0) ||
			(!!exe && w === exe) ||
			(!!file && `${w}.exe` === file) ||
			(!!w && `${w}.exe` === exe))
	);
}

/**
 * Given the board's app list, build the dock items. Each entry appears even if
 * closed (click = launch). Running windows are merged by identity. Remaining
 * open windows go to `otherWindows` so none becomes unreachable.
 * pinned_apps.json is never touched here.
 */
export function resolveDockApps<T extends DockAppLike>(
	options: BoardAppsOptions<T>
): BoardAppsResult<T> {
	const pinned = options.pinnedApps;
	const active = options.activeApps;
	const shouldFollow =
		options.enabled &&
		options.followBoard &&
		options.healthy !== false &&
		Array.isArray(options.taskbarApps) &&
		options.taskbarApps.length > 0;

	if (!shouldFollow) {
		return { mode: "pinned", items: pinned, otherWindows: [] };
	}

	const used = new Set<T>();
	const items: T[] = [];

	for (const wanted of options.taskbarApps ?? []) {
		// Prefer a running window (has hwnd / all_hwnds), then a pinned entry.
		const running = active.find((a) => matches(a, wanted));
		const pinnedMatch = pinned.find((a) => matches(a, wanted));
		const chosen = running ?? pinnedMatch;
		if (!chosen) {
			// Unknown app: keep the slot with the raw value so it is visible.
			const label = wanted.split(/[\\/]/).pop()!.replace(/\.exe$/i, "") || wanted;
			const placeholder = {
				name: label,
				path: wanted,
				icon: null,
				is_running: false,
				is_pinned: true
			} as T;
			items.push(placeholder);
			continue;
		}
		if (used.has(chosen)) continue;
		used.add(chosen);
		const merged: T = running
			? {
					...(pinnedMatch ?? {}),
					...running,
					is_pinned: true,
					icon: running.icon ?? pinnedMatch?.icon ?? null
				}
			: { ...chosen, is_pinned: true };
		items.push(merged);
	}

	const otherWindows = active.filter((a) => !used.has(a));
	return { mode: "board", items, otherWindows };
}

/** The taskbar apps list actually in effect for a context snapshot. */
export function effectiveTaskbarApps(
	context: { taskbarApps?: string[] | null } | null
): string[] {
	if (!context || !Array.isArray(context.taskbarApps)) return [];
	return context.taskbarApps.filter((entry) => typeof entry === "string" && entry.trim().length > 0);
}
