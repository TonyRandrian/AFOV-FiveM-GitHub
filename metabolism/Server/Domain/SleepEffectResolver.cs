using System;

namespace metabolism.Server.Domain
{
    public static class SleepEffectResolver
    {
        public const float MaxCriticalIntesity = 0.9f;
        

        public static float Resolve(CharacterGaugeStatus sleep)
        {
            GaugeDefinition definition = sleep.Definition;
            float threshold = definition.LowerCriticalThreshold;

            // maximum effect
            if (sleep.Value <= definition.DefaultMinValue)
                return 1f;

            // no effect
            if (threshold <= 0f || sleep.Value > threshold)
                return 0f;

            // critical zone
            float progress = (threshold - sleep.Value) / threshold;
            progress = Math.Max(0f, Math.Min(1f, progress));

            return progress * MaxCriticalIntesity;
        }
    }
}
