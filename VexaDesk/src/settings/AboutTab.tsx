// Modified for Vexa (2026-12-18).
// C5 identity and Bloom attribution. C2: the update section is removed.
import { FileDown, Upload, ExternalLink } from "lucide-react";
import { openUrl } from "@tauri-apps/plugin-opener";
import { SettingRow } from "./SettingRow";
import { vt } from "../locales";

interface AboutTabProps {
	appVersion: string;
	exportStatus: string;
	importStatus: string;
	handleExportSettings: () => void;
	handleImportSettings: () => void;
}

export function AboutTab({
	appVersion,
	exportStatus,
	importStatus,
	handleExportSettings,
	handleImportSettings
}: AboutTabProps) {
	const getExportLabel = () => {
		switch (exportStatus) {
			case "exported":
				return "Settings exported";
			case "error":
				return "Export failed";
			default:
				return "Export Settings";
		}
	};

	const getImportLabel = () => {
		switch (importStatus) {
			case "imported":
				return "Settings imported";
			case "error":
				return "Import failed";
			default:
				return "Import Settings";
		}
	};

	return (
		<div className="about-tab-container">
			<div className="about-header">
				<img src="/vexadesk.png" className="about-logo" alt="VexaDesk" draggable={false} />
				<h1 className="about-title">VexaDesk</h1>
				<p className="about-version">Version {appVersion}</p>
				<p className="about-credit">{vt("about.basedOn")}</p>
				<p className="about-credit">
					<button
						className="about-author"
						onClick={() => openUrl("https://github.com/little-systems/bloom")}
						title="Bloom on GitHub"
					>
						<ExternalLink size={12} />
						<span>{vt("about.upstream")}</span>
					</button>
				</p>
				<p className="about-credit">
					<button
						className="about-author"
						onClick={() => openUrl("https://github.com/8jnicolasj8/Vexa")}
						title="Vexa source code"
					>
						<ExternalLink size={12} />
						<span>{vt("about.source")}</span>
					</button>
				</p>
				<p className="about-credit">{vt("about.updatesOff")}</p>
			</div>

			<div className="setting-group-label setting-group-label--spaced">Data</div>
			<div className="setting-group">
				<SettingRow
					icon={FileDown}
					label={getExportLabel()}
					desc="Save settings to a file"
					action
					onClick={handleExportSettings}
				/>
				<SettingRow
					icon={Upload}
					label={getImportLabel()}
					desc="Load settings from a file"
					action
					divider={false}
					onClick={handleImportSettings}
				/>
			</div>
		</div>
	);
}
