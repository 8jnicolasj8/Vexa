// Modified for Vexa (2026-12-18).
// New Vexa strings in Spanish and English. Bloom 3.9.2 has no locale catalog,
// so these strings pick the language from the system/browser locale.
export type VexaLang = "es" | "en";

export function vexaLang(): VexaLang {
	try {
		const stored = localStorage.getItem("bloom-vexa-lang");
		if (stored === "es" || stored === "en") return stored;
	} catch {
		/* ignore */
	}
	const lang = (navigator.language || "en").toLowerCase();
	return lang.startsWith("es") ? "es" : "en";
}

const STRINGS: Record<string, { es: string; en: string }> = {
	"agents.title": { es: "Agentes de IA", en: "AI Agents" },
	"agents.empty": { es: "Sin eventos de agentes.", en: "No agent events yet." },
	"agents.estimated": { es: "estimado", en: "estimated" },
	"agents.offline": { es: "Sin conexión con Vexa Studio.", en: "Not connected to Vexa Studio." },
	"calendar.upcoming": { es: "Próximos eventos", en: "Upcoming events" },
	"calendar.add": { es: "Agregar evento", en: "Add event" },
	"calendar.title": { es: "Título", en: "Title" },
	"calendar.date": { es: "Fecha", en: "Date" },
	"calendar.time": { es: "Hora", en: "Time" },
	"calendar.duration": { es: "Duración (min)", en: "Duration (min)" },
	"calendar.save": { es: "Guardar", en: "Save" },
	"calendar.cancel": { es: "Cancelar", en: "Cancel" },
	"calendar.noEvents": { es: "Sin eventos próximos.", en: "No upcoming events." },
	"calendar.offline": { es: "Sin conexión con Vexa Studio.", en: "Not connected to Vexa Studio." },
	"calendar.noClient": {
		es: "Falta el Client ID de Google en Studio.",
		en: "Google Client ID is missing in Studio."
	},
	"calendar.reauth": {
		es: "La sesión de Google venció",
		en: "Google session expired"
	},
	"calendar.reconnect": { es: "Reconectar", en: "Reconnect" },
	"calendar.openStudio": {
		es: "Reconectar abre Vexa Studio.",
		en: "Reconnect opens Vexa Studio."
	},
	"alert.ok": { es: "Entendido", en: "Got it" },
	"weather.notice": {
		es: "El clima consulta una API externa y, sin ciudad, detecta tu ubicación por IP.",
		en: "Weather calls an external API and, without a city, detects your location by IP."
	},
	"dock.otherWindows": { es: "Otras ventanas", en: "Other windows" },
	"dock.settings": { es: "Ajustes", en: "Settings" },
	"dock.followBoard": {
		es: "Barra siguiendo la botonera activa",
		en: "Dock following the active board"
	},
	"about.basedOn": {
		es: "VexaDesk está basado en Bloom (GPL-3.0)",
		en: "VexaDesk is based on Bloom (GPL-3.0)"
	},
	"about.source": { es: "Código fuente (GPL-3.0)", en: "Source code (GPL-3.0)" },
	"about.upstream": { es: "Proyecto original: Bloom", en: "Original project: Bloom" },
	"about.updatesOff": {
		es: "Sin actualización automática en esta versión.",
		en: "No auto-update in this version."
	}
};

export function vt(key: string): string {
	const entry = STRINGS[key];
	if (!entry) return key;
	return entry[vexaLang()];
}
