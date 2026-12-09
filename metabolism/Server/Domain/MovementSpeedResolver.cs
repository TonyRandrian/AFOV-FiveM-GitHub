using System;
using System.Collections.Generic;

namespace metabolism.Server.Domain
{
    public static class MovementSpeedResolver
    {

        public static float Resolve(IEnumerable<CharacterGaugeStatus> gauges)
        {
            float multiplier = 1f;

            foreach (CharacterGaugeStatus gauge in gauges)
            {
                float coef = gauge.Definition.SpeedPenaltyCoef;

                if (coef <= 0f || gauge.Max <= 0f)
                    continue;

                float ratio = Math.Max(0f, Math.Min(1f, gauge.Value / gauge.Max));
                float penalty = (1f - ratio) * Math.Min(coef, 1f);

                multiplier *= 1f - penalty;
            }

            return multiplier;
        }
    }
}
