namespace metabolism.Server.Domain
{
    public class ConsumableDefinition
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public float GlobalHealAmount { get; set; }
        public float ZoneHealAmount { get; set; }
        public string Icon { get; set; }
    }
}
