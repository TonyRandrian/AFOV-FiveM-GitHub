import {
    Bandage,
    BriefcaseMedical,
    Coffee,
    Droplet,
    Footprints,
    Heart,
    Moon,
    Package,
    Sandwich,
    Sparkles,
    Thermometer,
    Toilet,
    Utensils,
    GlassWater,
    Wind,
} from "lucide-react";

// Display of each gauge (key = gauge Name in config.json).
// Colors follow the GTA V HUD: bright fill on a darker background of the same hue.
export const GAUGES = {
    PV:          { label: "Santé",       color: "114, 204, 114", icon: Heart },
    Apnea:       { label: "Oxygène",     color: "93, 182, 229",  icon: Wind,       autoHide: true },
    Stamina:     { label: "Endurance",   color: "240, 200, 80",  icon: Footprints, autoHide: true },
    Hunger:      { label: "Faim",        color: "234, 142, 80",  icon: Utensils },
    Thirst:      { label: "Soif",        color: "89, 172, 240",  icon: Droplet },
    Sleep:       { label: "Sommeil",     color: "171, 125, 226", icon: Moon },
    Hygiene:     { label: "Hygiène",     color: "95, 201, 180",  icon: Sparkles },
    Needs:       { label: "Besoins",     color: "194, 143, 84",  icon: Toilet },
    Temperature: { label: "Température", color: "224, 80, 80",   icon: Thermometer, format: "value", unit: "°C" },
};

const DEFAULT_GAUGE = { color: "220, 220, 220", icon: Package };

export function gaugeDisplay(gauge) {
    const display = GAUGES[gauge.Name] ?? DEFAULT_GAUGE;

    return {
        ...display,
        label: gauge.Label ?? display.label ?? gauge.Name,
    };
}

// under this ratio a bar flashes (like the GTA health bar when it is low)
export const CRITICAL_RATIO = 0.25;

// body temperature: under / over these values the number turns blue / red
export const TEMPERATURE_COLD = 35;
export const TEMPERATURE_HOT = 39;

// body parts, in the order of the heal menu
export const BODY_PARTS = [
    { id: "HEAD", label: "Tête" },
    { id: "TORSO", label: "Torse" },
    { id: "LEFT_ARM", label: "Bras gauche" },
    { id: "RIGHT_ARM", label: "Bras droit" },
    { id: "LEFT_LEG", label: "Jambe gauche" },
    { id: "RIGHT_LEG", label: "Jambe droite" },
];

export const INJURY_STATES = {
    HEALTHY: { label: "Sain", className: "is-healthy" },
    INJURED: { label: "Blessé", className: "is-injured" },
    CRITICAL: { label: "Critique", className: "is-critical" },
    DISABLED: { label: "Hors d'usage", className: "is-disabled" },
};

// icon of a consumable (key = Icon in consumables.json)
export const CONSUMABLE_ICONS = {
    bandage: Bandage,
    medkit: BriefcaseMedical,
    sandwich: Sandwich,
    water: GlassWater,
    coffee: Coffee,
};

export const DEFAULT_CONSUMABLE_ICON = Package;