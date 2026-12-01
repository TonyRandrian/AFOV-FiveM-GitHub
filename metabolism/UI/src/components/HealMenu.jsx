import { useState } from "react";

const ZONES = [
    { value: "HEAD", label: "Head" },
    { value: "TORSO", label: "Torso" },
    { value: "LEFT_ARM", label: "Left arm" },
    { value: "RIGHT_ARM", label: "Right arm" },
    { value: "LEFT_LEG", label: "Left leg" },
    { value: "RIGHT_LEG", label: "Right leg" }
];

function HealMenu({ consumables, onClose }) {
    const [targetZone, setTargetZone] = useState("TORSO");
    const resourceName = window.GetParentResourceName
        ? window.GetParentResourceName()
        : "metabolism";

    function post(endpoint, body) {
        fetch(`https://${resourceName}/${endpoint}`, {
            method: "POST",
            headers: { "Content-Type": "application/json; charset=UTF-8" },
            body: JSON.stringify(body || {})
        });
    }

    function useConsumable(consumableId) {
        post("useConsumable", { consumableId, targetZone });
    }

    function close() {
        post("closeHealMenu");
        onClose?.();
    }

    return (
        <div id="heal-menu">
            <div id="heal menu-header">
                <span>Manual Healing</span>
                <button onClick={close}>x</button>
            </div>

            <label>
                Target zone :

                <select value={targetZone} onChange={(e) => setTargetZone(e.target.value)}>
                    {
                        ZONES.map(z => (
                            <option key={z.value} value={z.value}>{z.label}</option>
                        ))
                    }
                </select>
            </label>

            <ul id="heal-menu-list">
                {(consumables || []).map(item => (
                    <li key={item.Id}>
                        <span>{item.Name}</span>
                        <span>x{item.Quantity}</span>
                        <button
                            disabled={item.Quantity <= 0}
                            onClick={() => useConsumable(item.Id)}
                        >
                            Use
                        </button>
                    </li>
                ))}
            </ul>
        </div>
    )
}

export default HealMenu;