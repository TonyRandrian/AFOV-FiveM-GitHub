// Calls to the client script (NUI callbacks registered in ClientMain.cs)
const resourceName = window.GetParentResourceName
    ? window.GetParentResourceName()
    : "metabolism";

export const isInGame = Boolean(window.GetParentResourceName);

export function post(endpoint, body) {
    // outside of FiveM (npm run dev) there is nobody to answer
    if (!isInGame) return Promise.resolve();

    return fetch(`https://${resourceName}/${endpoint}`, {
        method: "POST",
        headers: { "Content-Type": "application/json; charset=UTF-8" },
        body: JSON.stringify(body || {}),
    }).catch(() => {});
}

// native GTA menu sounds (HUD_FRONTEND_DEFAULT_SOUNDSET), played by the client
export const SOUNDS = {
    navigate: "NAV_UP_DOWN",
    leftRight: "NAV_LEFT_RIGHT",
    select: "SELECT",
    back: "BACK",
    error: "ERROR",
};

export function playSound(name) {
    post("playSound", { name });
}