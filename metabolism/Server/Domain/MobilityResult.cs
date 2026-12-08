namespace metabolism.Server.Domain
{
    public struct MobilityResult
    {
        public float SpeedActual { get; set; }
        public float MaxLoadActual { get; set; }
        public bool Overloaded { get; set; }
    }
}
