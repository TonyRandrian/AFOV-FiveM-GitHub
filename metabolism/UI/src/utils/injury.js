// Same rule as the server (InjuryStateResolver): the first threshold of body-part.json
// (DISABLED excepted) whose MinHealth is reached gives the state.
// Newtonsoft sends the enum as a number (0..3) or as a string, both are accepted.
const STATE_BY_INDEX = ["HEALTHY", "INJURED", "CRITICAL", "DISABLED"];

function stateName(value) {
    return typeof value === "number" ? STATE_BY_INDEX[value] : value;
}

export function getInjuryState(health, thresholds) {
    if (health <= 0) return "DISABLED";

    const match = (thresholds || []).find(
        (t) => stateName(t.State) !== "DISABLED" && health >= t.MinHealth
    );

    return match ? stateName(match.State) : "CRITICAL";
}

// { HEAD: { health, maxHealth, ratio, state }, ... } from the UPDATE_BODY_PART payload
export function indexBodyParts(bodyParts) {
    const result = {};

    for (const part of bodyParts || []) {
        const definition = part.BodyPart?.BodyPart ?? {};
        const health = part.BodyPart?.Health ?? 0;
        const maxHealth = definition.MaxHealth ?? 100;

        result[part.BodyPartName] = {
            health,
            maxHealth,
            ratio: maxHealth > 0 ? Math.max(0, Math.min(1, health / maxHealth)) : 0,
            state: part.State ?? getInjuryState(health, definition.InjuryThresholds),
        };
    }

    return result;
}