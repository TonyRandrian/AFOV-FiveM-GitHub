import { useEffect, useMemo, useState } from "react";
import StatusHud from "./components/StatusHud";
import HealthPanel from "./components/HealthPanel";
import HealMenu from "./components/HealMenu";
import SleepOverlay from "./components/SleepOverlay";
import { indexBodyParts } from "./utils/injury";

function App() {
    const [isHudVisible, setHudVisible] = useState(false);
    const [isAllHudVisible, setAllHudVisible] = useState(true);
    const [gauges, setGauges] = useState(null);
    const [bodyParts, setBodyParts] = useState(null);
    const [consumables, setConsumables] = useState([]);
    const [isHealMenuOpen, setHealMenuOpen] = useState(false);
    const [sleepIntensity, setSleepIntensity] = useState(0);

    // messages sent by the client script (SendNuiMessage)
    useEffect(() => {
        const handlers = {
            setHudVisible: setHudVisible,
            setAllHudVisible: setAllHudVisible,
            updateState: setGauges,
            updateBodyParts: setBodyParts,
            updateConsumables: setConsumables,
            toggleHealMenu: setHealMenuOpen,
            updateSleepEffect: setSleepIntensity,
        };

        const onMessage = (event) => {
            const handler = handlers[event.data?.action];
            if (handler) handler(event.data.value);
        };

        window.addEventListener("message", onMessage);
        return () => window.removeEventListener("message", onMessage);
    }, []);

    const parts = useMemo(() => indexBodyParts(bodyParts?.BodyParts), [bodyParts]);
    const hasData = gauges && bodyParts;

    return (
        <div id="container">
            {hasData && (
                <StatusHud
                    health={bodyParts.Health}
                    permanents={gauges.Permanents}
                    visible={isAllHudVisible}
                />
            )}

            {hasData && isHudVisible && isAllHudVisible && !isHealMenuOpen && (
                <HealthPanel health={bodyParts.Health} parts={parts} hiddens={gauges.Hiddens} />
            )}

            {isHealMenuOpen && (
                <HealMenu consumables={consumables} parts={parts} onClose={() => setHealMenuOpen(false)} />
            )}

            <SleepOverlay intensity={sleepIntensity} />
        </div>
    );
}

export default App;