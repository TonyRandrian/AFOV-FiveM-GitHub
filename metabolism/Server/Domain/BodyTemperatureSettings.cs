namespace metabolism.Server.Domain
{
    public class BodyTemperatureSettings
    {
        public float NormalCelsius { get; set; }
        public float ComfortMinCelsius { get; set; }
        public float ComfortMaxCelsius { get; set; }
        public float ColdSensitivity { get; set; }
        public float HeatSensitivity { get; set; }
        public float ResponseSeconds { get; set; }
        public TemperatureEffectsSettings Effects { get; set; }
    }
}
