// Key hints at the bottom right of the screen, like the GTA "instructional buttons"
// buttons = [{ keys: ["↑", "↓"], label: "Naviguer" }, ...]
function InstructionalButtons({ buttons }) {
    return (
        <div className="instructional-buttons text-shadow">
            {buttons.map(({ keys, label }) => (
                <div key={label} className="instructional-button">
                    {keys.map((key) => (
                        <span key={key} className="key">{key}</span>
                    ))}
                    <span>{label}</span>
                </div>
            ))}
        </div>
    );
}

export default InstructionalButtons;