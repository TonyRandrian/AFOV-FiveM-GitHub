using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace metabolism.Server.Domain
{
    public static class MobilityResolver
    {

        public static MobilityResult ResolveSpeedAndLoad(
            IEnumerable<CharacterGaugeStatus> gauges,
            CharacterCharacteristic speed,
            CharacterCharacteristic maxLoad,
            CharacterCharacteristic weight,
            MobilityTuning tuning)
        {
            List<CharacterGaugeStatus> list = gauges as List<CharacterGaugeStatus> ?? gauges.ToList();

            float pHunger = StatePenalty(list, GaugeNames.Hunger, tuning);
            float pStamina = StatePenalty(list, GaugeNames.Stamina, tuning);
            float pSleep = StatePenalty(list, GaugeNames.Sleep, tuning);

            // effective capacity first
            float maxLoadActual = (maxLoad?.MaxValue ?? 0f)
                * (1f - pHunger) * (1f - pStamina) * (1f - pSleep);

            // load penalty uses the effective capacity
            float pCharge = ChargePenalty(weight, maxLoadActual, tuning);

            // effective speed (load, hunger, fatigue, sleep) with a floor
            float speedMax = speed?.MaxValue ?? 1f;
            float speedActual = speedMax
                * (1f - pCharge) * (1f - pHunger) * (1f - pStamina) * (1f - pSleep);

            speedActual = Math.Max(speedMax * tuning.SpeedFloor, speedActual);

            float weightVal = weight?.ActualValue ?? 0f;

            return new MobilityResult
            {
                SpeedActual = speedActual,
                MaxLoadActual = maxLoadActual,
                Overloaded = maxLoadActual > 0f && weightVal >= maxLoadActual
            };
        }

        public static float ResolveAgility(
            IEnumerable<CharacterGaugeStatus> gauges,
            CharacterCharacteristic agility,
            CharacterCharacteristic maxLoad,
            CharacterCharacteristic weight,
            MobilityTuning tuning)
        {
            List<CharacterGaugeStatus> list = gauges as List<CharacterGaugeStatus> ?? gauges.ToList();

            float pThirst = StatePenalty(list, GaugeNames.Thirst, tuning);
            float pStamina = StatePenalty(list, GaugeNames.Stamina, tuning);
            float pSleep = StatePenalty(list, GaugeNames.Sleep, tuning);

            float maxLoadActual = ResolveMaxLoadActual(list, maxLoad, tuning);
            float pCharge = ChargePenalty(weight, maxLoadActual, tuning);

            float agilityMax = agility?.MaxValue ?? 100f;
            float agilityActual = agilityMax
                * (1f - pThirst) * (1f - pSleep) * (1f - pStamina) * (1f - pCharge);

            return Math.Max(0f, agilityActual);
        }

        public static float ResolveMaxLoadActual(
            IEnumerable<CharacterGaugeStatus> gauges,
            CharacterCharacteristic maxLoad,
            MobilityTuning tuning
            )
        {
            List<CharacterGaugeStatus> list = gauges as List<CharacterGaugeStatus> ?? gauges.ToList();

            float pHunger = StatePenalty(list, GaugeNames.Hunger, tuning);
            float pStamina = StatePenalty(list, GaugeNames.Stamina, tuning);
            float pSleep = StatePenalty(list, GaugeNames.Sleep, tuning);

            return (maxLoad?.MaxValue ?? 0f) * (1f - pHunger) * (1f - pStamina) * (1f - pSleep);
        }

        public static float ResolveClimbAnimRate(float agilityActual, float agilityMax, MobilityTuning tuning)
        {
            float ratio = agilityMax > 0f ? agilityActual / agilityMax : 0f;

            return tuning.Climb.BaseRate + ratio * tuning.Climb.AgilityBonusCoef;
        }

        public static float ResolveJumpStaminaCost(
            float agilityActual,
            float agilityMax,
            float weightActual,
            float maxLoadActual,
            MobilityTuning tuning)
        {
            float agilityRatio = agilityMax > 0f ? agilityActual / agilityMax : 0f;
            float agilityJumpReduction = agilityRatio * tuning.Jump.AgilityReductionCoef;

            float weightJumpPenalty = maxLoadActual > 0f
                ? (weightActual / maxLoadActual) * tuning.Jump.WeightPenaltyCost
                : tuning.Jump.WeightPenaltyCost;

            float cost = tuning.Jump.BaseStaminaCost
                * (1f - agilityJumpReduction)
                * (1f + weightJumpPenalty);

            return Math.Max(0f, cost);
        }

        private static float StatePenalty(
            IEnumerable<CharacterGaugeStatus> gauges,
            string gaugeName,
            MobilityTuning tuning)
        {
            StatePenaltyRule rule = tuning.GetPenalty(gaugeName);

            if (rule == null)
                return 0f;

            CharacterGaugeStatus gauge = gauges.FirstOrDefault(g => g.Definition.Name == gaugeName);
            if (gauge == null || gauge.Max <= 0f)
                return 0f;

            float threshold = rule.ComfortThreshold;
            if (threshold <= 0f)
                return 0f;

            float ratio = gauge.Value / gauge.Max;
            float severity = Clamp((threshold - ratio) / threshold, 0f, 1f);

            return severity * Clamp(rule.Coef, 0f, 1f);
        }


        private static float ChargePenalty(CharacterCharacteristic weight, float maxLoadActual, MobilityTuning tuning)
        {
            float weightVal = weight?.ActualValue ?? 0f;
            float ratio = maxLoadActual > 0f ? Math.Min(1f, weightVal / maxLoadActual) : 1f;

            return ratio * Clamp(tuning.LoadPenaltyCoef, 0f, 1f);
        }

        private static float Clamp(float value, float min, float max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
