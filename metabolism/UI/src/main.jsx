import { createRoot } from "react-dom/client";
import "@fontsource/barlow-condensed/500.css";
import "@fontsource/barlow-condensed/600.css";
import "@fontsource/barlow-condensed/700.css";
import "@fontsource/barlow-condensed/700-italic.css";
import "./assets/css/theme.css";
import App from "./App.jsx";

createRoot(document.getElementById("root")).render(<App />);

// npm run dev in a browser: fake game data to work on the styles (not included in the build)
if (import.meta.env.DEV && !window.GetParentResourceName) {
    import("./dev/mock.js");
}