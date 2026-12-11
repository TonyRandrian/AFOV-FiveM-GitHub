import Gauge from "./Gauge";

// Always visible, next to the minimap: health + the "Permanent" gauges of config.json
function StatusHud({ health, permanents, visible }) {
    const healthGauge = { Name: "PV", Value: health.Health, Max: health.MaxHealth };

    return (
        <div className={`status-hud ${visible ? "" : "is-hidden"}`}>
            <Gauge gauge={healthGauge} />
            {permanents.map((gauge) => (
                <Gauge key={gauge.Name} gauge={gauge} />
            ))}
        </div>
    );
}

export default StatusHud;