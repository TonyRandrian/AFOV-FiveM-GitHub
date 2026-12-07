import '../assets/css/sleep-overlay.css'

const MAX_COVER = 44;

function SleepOverlay({ intensity }) {
    const clamped = Math.max(0, Math.min(1, intensity));
    const lidCover = clamped * MAX_COVER;

    return (
        <div className="sleep-overlay" aria-hidden="true">
            <div className="sleep-lid sleep-lid--top" style={{ height: `${lidCover}` }}></div>
            <div className="sleep-lid sleep-lid--bottom" style={{ height: `${lidCover}` }}></div>
        </div>
    )
}

export default SleepOverlay;