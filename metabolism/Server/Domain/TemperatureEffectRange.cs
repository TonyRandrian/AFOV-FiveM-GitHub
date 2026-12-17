using System;

namespace metabolism.Server.Domain
{
    public class TemperatureEffectRange
    {
        public float StartCelsius { get; set; }
        public float FullCelsius { get; set; }
        public float Strength { get; set; }


        public float Resolve(float bodyCelsius)
        {
            float range = FullCelsius - StartCelsius;

            if (range == 0f)
                return 0f;

            float progress = (bodyCelsius - StartCelsius) / range;
            progress = Math.Max(0f, Math.Min(1f, progress));

            return progress * Strength;
        }
    }
}
