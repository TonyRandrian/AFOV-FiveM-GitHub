import BodyRepresentation from "./BodyRepresentation";
import Gauge from "./Gauge";
import GtaMenu from "./GtaMenu";
import { BODY_PARTS, INJURY_STATES } from "../config/hud";

// Detailed panel (K): body parts state + the "Hidden" gauges of config.json
function HealthPanel({ health, parts, hiddens }) {
    return (
        <GtaMenu
            className="health-panel"
            title="Santé"
            subtitle="État du personnage"
            counter={`${Math.round(health.Health)} / ${Math.round(health.MaxHealth)} PV`}
            bannerColor="150, 28, 28"
        >
            <div className="health-panel-top">
                <BodyRepresentation parts={parts} />

                <div className="body-part-list">
                    {BODY_PARTS.map(({ id, label }) => {
                        const part = parts[id];
                        const state = INJURY_STATES[part?.state ?? "HEALTHY"];

                        return (
                            <div key={id} className="body-part-item text-shadow">
                                <span>{label}</span>
                                <span className={`state-badge ${state.className}`}>
                                    {state.label}
                                    {part ? ` · ${Math.round(part.ratio * 100)}%` : ""}
                                </span>
                            </div>
                        );
                    })}
                </div>
            </div>

            {hiddens.length > 0 && (
                <div className="health-panel-needs">
                    {hiddens.map((gauge) => (
                        <Gauge key={gauge.Name} gauge={gauge} detailed />
                    ))}
                </div>
            )}
        </GtaMenu>
    );
}

export default HealthPanel;