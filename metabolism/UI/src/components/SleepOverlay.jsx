import '../assets/css/sleep-overlay.css'
import { useEffect, useRef } from 'react';

const EYE_OPEN = 90;
const EYE_MIN = 24;
const SMOOTH = 0.08;

function targetOpen(intensity) {
    const c = Math.max(0, Math.min(1, intensity));
    return EYE_OPEN - c * (EYE_OPEN - EYE_MIN);
}

function SleepOverlay({ intensity }) {
    const eyeRef = useRef(null);
    const currentRef = useRef(EYE_OPEN);
    const targetRef = useRef(EYE_OPEN);

    targetRef.current = targetOpen(intensity);

    useEffect(() => {
        let raf;
        const tick = () => {
            currentRef.current += (targetRef.current - currentRef.current) * SMOOTH;
            if (eyeRef.current) {
                eyeRef.current.style.setProperty("--open", currentRef.current.toFixed(2) + "%");
            }
            raf = requestAnimationFrame(tick);
        };
        raf = requestAnimationFrame(tick);
        return () => cancelAnimationFrame(raf);
    }, []);

    const isVisible = Math.max(0, Math.min(1, intensity)) > 0;

    return (
        <div
            className="sleep-overlay"
            aria-hidden="true"
            style={{ opacity: isVisible ? 1 : 0 }}
        >
            <div ref={eyeRef} className="sleep-eye" style={{ "--open": EYE_OPEN + "%" }}></div>
        </div>
    );
}

export default SleepOverlay;