using System;

namespace metabolism.Server.Domain
{
    public class FlyEffectResolver
    {
        public const float MinCriticalIntensity = 0.01f;


        public static float Resolve(CharacterGaugeStatus hygiene)
        {
            float threshold = hygiene.Definition.LowerCriticalThreshold;

            if (threshold <= 0f || hygiene.Value > threshold)
                return 0f;

            float progress = (threshold - hygiene.Value) / threshold;
            progress = Math.Max(0f, Math.Min(1f, progress));

            return Math.Max(MinCriticalIntensity, progress);
        }
    }
}
