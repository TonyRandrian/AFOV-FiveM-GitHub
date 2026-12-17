using metabolism.Shared;
using System;

namespace metabolism.Server.Domain
{
    public class CharacterGaugeStatus
    {
        public Guid Id { get; set; }
        public GaugeDefinition Definition { get; }
        public float Value { get; set; }
        public float Max { get; set; }
        public float DrainPerSecond { get; }
        public float RegenPerSecond { get; }
        private float _secondsSinceActive;


        public CharacterGaugeStatus(GaugeDefinition def)
        {
            Definition = def;
            Max = def.DefaultMaxValue;
            Value = def.DefaultStartValue ?? def.DefaultMaxValue;
            DrainPerSecond = def.DefaultVariationDrain;
            RegenPerSecond = def.DefaultVariationRegen;
            _secondsSinceActive = 0f;
        }

        public void Drain(float seconds)
        {
            Value = Math.Max(Definition.DefaultMinValue, Value - DrainPerSecond * seconds);
            _secondsSinceActive = 0f;
        }

        public void Regen(float seconds)
        {
            _secondsSinceActive += seconds;

            if (_secondsSinceActive < Definition.RegenDelay)
                return;

            Value = Math.Min(Max, Value + RegenPerSecond * seconds);
        }

        public InjuryState GetInjuryState()
        {
            return GaugeStateResolver.Resolve(this);
        }

        public void Reset()
        {
            Value = Definition.DefaultStartValue ?? Max;
            _secondsSinceActive = 0f;
        }
    }
}