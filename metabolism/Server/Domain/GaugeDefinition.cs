using System;

namespace metabolism.Server.Domain
{
    public class GaugeDefinition
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public float? UpperCriticalThreshold { get; set; }
        public float LowerCriticalThreshold { get; set; }
        public float DefaultMaxValue { get; set; }
        public float DefaultMinValue { get; set; }
        public float DefaultVariationRegen { get; set; }
        public float DefaultVariationDrain { get; set; }
        public GaugeVariationCondition VariationCondition { get; set; }
        public GaugeDisplayTypeEnum DisplayType { get; set; }
        public float RegenDelay { get; set; } = 0f;
        public float SpeedPenaltyCoef { get; set; } = 0f;
        public float? DefaultStartValue { get; set; }
    }
}
