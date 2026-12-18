// Modified for Vexa (2026-12-18).
// C2: remote announcements from the Bloom site are disabled and emptied.
// VexaDesk makes no network request for announcements.
import { useCallback, useState } from "react";

export interface Announcement {
	id: string;
	severity: "info" | "warning";
	title: string;
	body: string;
	url?: string;
}

export function useAnnouncement() {
	const [announcement] = useState<Announcement | null>(null);
	const dismiss = useCallback(() => {}, []);
	return { announcement, dismissed: true, dismiss };
}
