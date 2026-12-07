import { useState, useEffect } from "react";
import "./App.css";
import Gauge from "./components/Gauge";
import BodyRepresentation from "./components/BodyRepresentation";
import HealMenu from "./components/HealMenu";
import SleepOverlay from './components/SleepOverlay';


function App() {
  const [isHudVisible, setHudVisible] = useState(false);
  const [isAllHudVisible, setAllHudVisible] = useState(true);
  const [gauges, setGauges] = useState(null);
  const [bodyParts, setBodyParts] = useState(null);
  const [consumables, setConsumables] = useState([]);
  const [isHealMenuOpen, setHealMenuOpen] = useState(false);
  const [sleepIntensity, setSleepIntensity] = useState(0);

  useEffect(() => {
    const handler = (event) => {
      if (event.data.action === "setHudVisible") {
        setHudVisible(event.data.value);
      }
      else if (event.data.action === "updateState") {
        setGauges(event.data.value);
      }
      else if (event.data.action === "setAllHudVisible") {
        setAllHudVisible(event.data.value);
      }
      else if (event.data.action === "updateBodyParts") {
        setBodyParts(event.data.value);
      }
      else if (event.data.action === "updateConsumables") {
        setConsumables(event.data.value);
      }
      else if (event.data.action === "toggleHealMenu") {
        setHealMenuOpen(event.data.value);
      }
      else if (event.data.action === "updateSleepEffect") {
        setSleepIntensity(event.data.value);
      }
    };

    window.addEventListener("message", handler);
    return () => window.removeEventListener("message", handler);
  }, []);

  return (
    <div id="container">
      {
        !isHealMenuOpen && gauges && bodyParts && isAllHudVisible && (
          <div id="permanent-gauge-container">
            <Gauge
              key="PV"
              label="PV"
              color="rgb(0, 85, 0)"
              value={bodyParts.Health.Health}
              maxValue={bodyParts.Health.MaxHealth}
            />
            {
              gauges.Permanents.map(gauge => (
                <Gauge
                  key={gauge.Name}
                  label={gauge.Name}
                  color="rgb(0, 85, 0)"
                  value={gauge.Value}
                  maxValue={gauge.Max}
                />
              ))
            }
          </div>
        )
      }

      {
        !isHealMenuOpen && bodyParts && isHudVisible && isAllHudVisible && (
          <div id="body-part-container" /*style={{ display: "flex", flexDirection: "column", color: "red" }}*/>
            {
              <BodyRepresentation bodyParts={bodyParts.BodyParts} />
            }
          </div>
        )
      }

      {
        isHealMenuOpen && (
          <HealMenu consumables={consumables} onClose={() => setHealMenuOpen(false)} />
        )
      }

      {
        !isHealMenuOpen && gauges && isHudVisible && isAllHudVisible && (
          <div id="hidden-gauge-container">
            {
              gauges.Hiddens.map(gauge => (

                gauge.Name !== "Temperature" ?
                  <Gauge
                    key={gauge.Name}
                    label={gauge.Name}
                    color="rgb(128, 126, 126)"
                    value={gauge.Value}
                    maxValue={gauge.Max} />
                  :
                  <div>
                    <span>{gauge.Name}</span> :
                    <span> {gauge.Value}</span>
                  </div>
              ))
            }
          </div>
        )
      }

      <SleepOverlay intensity={sleepIntensity} />
    </div>
  );
}

export default App;
