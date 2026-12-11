import { useEffect, useState } from "react";
import { ChevronLeft, ChevronRight, Crosshair } from "lucide-react";
import BodyRepresentation from "./BodyRepresentation";
import GtaMenu from "./GtaMenu";
import InstructionalButtons from "./InstructionalButtons";
import { BODY_PARTS, CONSUMABLE_ICONS, DEFAULT_CONSUMABLE_ICON } from "../config/hud";
import { SOUNDS, playSound, post } from "../utils/nui";

const ZONE_ROW = 0;
const CLOSE_KEYS = ["Escape", "Backspace", "g", "G"];

const HINTS = [
    { keys: ["↑", "↓"], label: "Naviguer" },
    { keys: ["←", "→"], label: "Zone" },
    { keys: ["Entrée"], label: "Utiliser" },
    { keys: ["Échap"], label: "Fermer" },
];

// Heal menu (/heal or G), GTA interaction-menu style.
// Row 0 = target body part ("< Torse >"), then one row per consumable.
// Keyboard: up/down to move, left/right to change the zone, Enter to use, Escape to close.
function HealMenu({ consumables, parts, onClose }) {
    const [selected, setSelected] = useState(ZONE_ROW);
    const [zoneIndex, setZoneIndex] = useState(1); // TORSO

    const items = consumables || [];
    const rowCount = items.length + 1;
    const zone = BODY_PARTS[zoneIndex];
    const selectedItem = selected > ZONE_ROW ? items[selected - 1] : null;
    const targetPart = parts[zone.id];

    function close() {
        playSound(SOUNDS.back);
        post("closeHealMenu");
        onClose?.();
    }

    function move(delta) {
        setSelected((current) => (current + delta + rowCount) % rowCount);
        playSound(SOUNDS.navigate);
    }

    function changeZone(delta) {
        setZoneIndex((current) => (current + delta + BODY_PARTS.length) % BODY_PARTS.length);
        playSound(SOUNDS.leftRight);
    }

    function consume(item) {
        if (!item || item.Quantity <= 0) {
            playSound(SOUNDS.error);
            return;
        }

        playSound(SOUNDS.select);
        post("useConsumable", { consumableId: item.Id, targetZone: zone.id });
    }

    // keyboard navigation (the NUI has the focus while the menu is open)
    useEffect(() => {
        function onKeyDown(event) {
            if (CLOSE_KEYS.includes(event.key)) close();
            else if (event.key === "ArrowUp") move(-1);
            else if (event.key === "ArrowDown") move(1);
            else if (event.key === "ArrowLeft") changeZone(-1);
            else if (event.key === "ArrowRight") changeZone(1);
            else if (event.key === "Enter" && selectedItem) consume(selectedItem);
            else return;

            event.preventDefault();
        }

        window.addEventListener("keydown", onKeyDown);
        return () => window.removeEventListener("keydown", onKeyDown);
    });

    const description = selected === ZONE_ROW
        ? <>Choisis la partie du corps à soigner avec <strong>←</strong> <strong>→</strong>.</>
        : selectedItem && selectedItem.Quantity > 0
            ? <>Utiliser <strong>{selectedItem.Name}</strong> sur : <strong>{zone.label}</strong>.</>
            : <>Tu n'as plus de <strong>{selectedItem?.Name}</strong>.</>;

    return (
        <>
            <GtaMenu
                title="Soins"
                subtitle="Consommables"
                counter={`${selected + 1}/${rowCount}`}
                bannerColor="30, 110, 60"
                description={description}
            >
                <div
                    className={`gta-menu-row ${selected === ZONE_ROW ? "is-selected" : ""}`}
                    onMouseEnter={() => setSelected(ZONE_ROW)}
                >
                    <Crosshair className="row-icon" />
                    <span className="row-label">Zone ciblée</span>
                    <span className="row-right">
                        <span className="row-arrow" onClick={() => changeZone(-1)}><ChevronLeft /></span>
                        <span>{zone.label}</span>
                        <span className="row-arrow" onClick={() => changeZone(1)}><ChevronRight /></span>
                    </span>
                </div>

                <div className="gta-menu-separator">Inventaire</div>

                {items.length === 0 && (
                    <div className="gta-menu-row is-disabled">
                        <span className="row-label">Aucun consommable</span>
                    </div>
                )}

                {items.map((item, index) => {
                    const row = index + 1;
                    const Icon = CONSUMABLE_ICONS[item.Icon] ?? DEFAULT_CONSUMABLE_ICON;
                    const classes = [
                        "gta-menu-row",
                        selected === row ? "is-selected" : "",
                        item.Quantity <= 0 ? "is-disabled" : "",
                    ].join(" ");

                    return (
                        <div
                            key={item.Id}
                            className={classes}
                            onMouseEnter={() => setSelected(row)}
                            onClick={() => consume(item)}
                        >
                            <Icon className="row-icon" />
                            <span className="row-label">{item.Name}</span>
                            <span className="row-right">x{item.Quantity}</span>
                        </div>
                    );
                })}
            </GtaMenu>

            {/* character preview: the targeted zone is outlined */}
            <div className="heal-preview fade-enter">
                <BodyRepresentation parts={parts} target={zone.id} />
                <div className="heal-preview-caption text-shadow">
                    <span>{zone.label}</span>
                    <span>{targetPart ? `${Math.round(targetPart.ratio * 100)}%` : "-"}</span>
                </div>
            </div>

            <InstructionalButtons buttons={HINTS} />
        </>
    );
}

export default HealMenu;