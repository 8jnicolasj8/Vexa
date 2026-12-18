// Modified for Vexa (2026-12-18).
// Pure logic tests for F4. Run with: bun test scripts/boardApps.test.ts
import { describe, expect, test } from "bun:test";
import { effectiveTaskbarApps, resolveDockApps, type DockAppLike } from "../src/dock/boardApps";

const app = (over: Partial<DockAppLike>): DockAppLike => ({
	name: "App",
	path: "C:/Apps/app.exe",
	icon: "icon",
	is_running: true,
	...over
});

const pinned: DockAppLike[] = [
	app({ name: "Pinned", path: "C:/Apps/pinned.exe", is_running: false, is_pinned: true }),
	app({ name: "Browser", path: "C:/Apps/browser.exe", is_running: false, is_pinned: true })
];

const running: DockAppLike[] = [
	app({ name: "Code", path: "C:/Apps/code.exe", hwnd: 10 }),
	app({ name: "Spotify", path: "C:/Apps/spotify.exe", hwnd: 20 }),
	app({ name: "Term", path: "C:/Apps/term.exe", hwnd: 30 })
];

describe("resolveDockApps", () => {
	test("uses pinned apps when Vexa is disabled or not following the board", () => {
		const off = resolveDockApps({
			enabled: false,
			followBoard: true,
			taskbarApps: ["C:/Apps/code.exe"],
			pinnedApps: pinned,
			activeApps: running
		});
		expect(off.mode).toBe("pinned");
		expect(off.items).toEqual(pinned);
		expect(off.otherWindows).toEqual([]);

		const noFollow = resolveDockApps({
			enabled: true,
			followBoard: false,
			taskbarApps: ["C:/Apps/code.exe"],
			pinnedApps: pinned,
			activeApps: running
		});
		expect(noFollow.mode).toBe("pinned");
	});

	test("uses pinned apps when the board has no list", () => {
		const result = resolveDockApps({
			enabled: true,
			followBoard: true,
			taskbarApps: [],
			pinnedApps: pinned,
			activeApps: running
		});
		expect(result.mode).toBe("pinned");
	});

	test("follows the board list, merges running state and keeps pinned untouched", () => {
		const pinnedBefore = JSON.stringify(pinned);
		const result = resolveDockApps({
			enabled: true,
			followBoard: true,
			taskbarApps: ["C:/Apps/code.exe", "C:/Apps/browser.exe", "C:/Apps/spotify.exe"],
			pinnedApps: pinned,
			activeApps: running
		});
		expect(result.mode).toBe("board");
		expect(result.items.map((i) => i.name)).toEqual(["Code", "Browser", "Spotify"]);
		expect(result.items[0].hwnd).toBe(10);
		expect(result.items[1].is_running).toBe(false);
		expect(result.items[2].is_running).toBe(true);
		expect(result.otherWindows.map((i) => i.name)).toEqual(["Term"]);
		expect(JSON.stringify(pinned)).toBe(pinnedBefore);
	});

	test("a closed board app still appears in the dock so a click can launch it", () => {
		const result = resolveDockApps({
			enabled: true,
			followBoard: true,
			taskbarApps: ["C:/Apps/closed.exe"],
			pinnedApps: pinned,
			activeApps: running
		});
		expect(result.items).toHaveLength(1);
		expect(result.items[0].path).toBe("C:/Apps/closed.exe");
		expect(result.items[0].is_running).toBe(false);
		expect(result.items[0].is_pinned).toBe(true);
	});

	test("matches entries by name, executable or path without .exe", () => {
		const result = resolveDockApps({
			enabled: true,
			followBoard: true,
			taskbarApps: ["spotify", "cod"],
			pinnedApps: pinned,
			activeApps: running
		});
		expect(result.items[0].name).toBe("Spotify");
		expect(result.items[1].path).toBe("cod");
		expect(result.items[1].is_running).toBe(false);
	});

	test("other windows never lose a running window", () => {
		const result = resolveDockApps({
			enabled: true,
			followBoard: true,
			taskbarApps: ["Code"],
			pinnedApps: pinned,
			activeApps: running
		});
		const allNames = [...result.items, ...result.otherWindows].map((i) => i.name);
		expect(allNames).toEqual(["Code", "Spotify", "Term"]);
	});

	test("effectiveTaskbarApps filters empty values", () => {
		expect(effectiveTaskbarApps(null)).toEqual([]);
		expect(effectiveTaskbarApps({ taskbarApps: ["a", "", "  ", "b"] })).toEqual(["a", "b"]);
	});
});
