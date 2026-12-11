import "../assets/css/hud.css";
import { CRITICAL_RATIO, TEMPERATURE_COLD, TEMPERATURE_HOT, gaugeDisplay } from "../config/hud";

// One gauge, GTA style: icon + bar (bright fill on a darker background of the same hue).
// gauge = { Name, Value, Max, Min? } as sent by the server.
// detailed = label and percentage above the bar (health panel).
function Gauge({ gauge, detailed = false }) {
    const display = gaugeDisplay(gauge);
    const Icon = display.icon;
    const min = gauge.Min ?? 0;
    const range = gauge.Max - min;
    const ratio = range > 0 ? Math.max(0, Math.min(1, (gauge.Value - min) / range)) : 0;

    // number only (temperature)
    if (display.format === "value") {
        const temperatureClass =
            gauge.Value <= TEMPERATURE_COLD ? "is-cold" :
            gauge.Value >= TEMPERATURE_HOT ? "is-hot" : "";

        return (
            <div className={`gauge ${detailed ? "is-detailed" : ""}`} style={{ "--gauge-color": display.color }}>
                <div className="gauge-icon"><Icon /></div>
                <div className="gauge-content">
                    {detailed && <div className="gauge-label text-shadow"><span>{display.label}</span></div>}
                    <div className={`gauge-number text-shadow ${temperatureClass}`}>
                        {Number(gauge.Value).toFixed(1)}{display.unit ?? ""}
                    </div>
                </div>
            </div>
        );
    }

    const isCritical = ratio <= CRITICAL_RATIO;
    // oxygen / stamina: hidden when full, like the GTA bars
    const isFaded = !detailed && display.autoHide && ratio >= 0.999;

    const classes = [
        "gauge",
        detailed ? "is-detailed" : "",
        isCritical ? "is-critical" : "",
        isFaded ? "is-faded" : "",
    ].join(" ");

    return (
        <div className={classes} style={{ "--gauge-color": display.color }}>
            <div className="gauge-icon"><Icon /></div>
            <div className="gauge-content">
                {detailed && (
                    <div className="gauge-label text-shadow">
                        <span>{display.label}</span>
                        <span className="gauge-value">{Math.round(ratio * 100)}%</span>
                    </div>
                )}
                <div className="gauge-bar">
                    <div className="gauge-fill" style={{ width: `${ratio * 100}%` }} />
                </div>
            </div>
        </div>
    );
}

export default Gauge;