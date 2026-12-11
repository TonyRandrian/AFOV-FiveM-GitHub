import "../assets/css/menu.css";

// Frame of a GTA interaction-menu style window: banner, subtitle bar, body, description
function GtaMenu({ title, subtitle, counter, bannerColor, description, className = "", style, children }) {
    return (
        <div className={`gta-menu fade-enter ${className}`} style={style}>
            <div className="gta-menu-banner" style={bannerColor ? { "--banner-color": bannerColor } : undefined}>
                <span className="gta-menu-title">{title}</span>
            </div>

            <div className="gta-menu-subtitle">
                <span>{subtitle}</span>
                {counter && <span className="counter">{counter}</span>}
            </div>

            <div className="gta-menu-body">{children}</div>

            {description && <div className="gta-menu-description">{description}</div>}
        </div>
    );
}

export default GtaMenu;