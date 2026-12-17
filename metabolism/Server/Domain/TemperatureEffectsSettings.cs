namespace metabolism.Server.Domain
{
    public class TemperatureEffectsSettings
    {
        public TemperatureEffectRange Shiver { get; set; } = new TemperatureEffectRange();
        public TemperatureEffectRange Slowdown { get; set; } = new TemperatureEffectRange();
        public TemperatureEffectRange ColdDamage { get; set; } = new TemperatureEffectRange();
        public TemperatureEffectRange Thirst { get; set; } = new TemperatureEffectRange();
        public TemperatureEffectRange Blur { get; set; } = new TemperatureEffectRange();
        public TemperatureEffectRange HeatDamage { get; set; } = new TemperatureEffectRange();
    }
}
