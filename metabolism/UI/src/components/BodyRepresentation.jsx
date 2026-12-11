import "../assets/css/body.css";
import { INJURY_STATES } from "../config/hud";

// Front view: the character's right side is on the left of the drawing.
const ZONES = {
    HEAD: <circle cx="100" cy="38" r="25" />,
    TORSO: (
        <path d="M89 66 L111 66 L113 76 Q138 79 143 92 L136 150 Q130 176 132 204 L68 204 Q70 176 64 150 L57 92 Q62 79 87 76 Z" />
    ),
    RIGHT_ARM: <rect x="31" y="88" width="22" height="128" rx="11" transform="rotate(9 42 88)" />,
    LEFT_ARM: <rect x="147" y="88" width="22" height="128" rx="11" transform="rotate(-9 158 88)" />,
    RIGHT_LEG: <rect x="70" y="210" width="27" height="155" rx="12" transform="rotate(3 83 210)" />,
    LEFT_LEG: <rect x="103" y="210" width="27" height="155" rx="12" transform="rotate(-3 116 210)" />,
};

// parts = result of indexBodyParts(); target = zone highlighted (heal menu)
function BodyRepresentation({ parts, target }) {
    return (
        <svg className="body-silhouette" viewBox="0 0 200 380" xmlns="http://www.w3.org/2000/svg">
            {Object.entries(ZONES).map(([zone, shape]) => {
                const state = parts?.[zone]?.state ?? "HEALTHY";
                const classes = [
                    "body-zone",
                    INJURY_STATES[state]?.className ?? "is-healthy",
                    zone === target ? "is-target" : "",
                ].join(" ");

                return (
                    <g key={zone} className={classes}>
                        {shape}
                    </g>
                );
            })}
        </svg>
    );
}

export default BodyRepresentation;