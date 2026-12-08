using System.Collections.Generic;

namespace metabolism.Server.Domain
{
    public class MobilityTuning
    {
        // Minimum fraction of SPEED.MaxValue the player can be slowed to
        public float SpeedFloor { get; set; } = 0.4f;

        // Max share of speed/agility the carried load can remove (at/over capacity)
        public float LoadPenaltyCoef { get; set; } = 0.5f;

        // One rule per state gauge (Hunger, Thirst, Stamina, Sleep)
        public Dictionary<string, StatePenaltyRule> Penalties { get; set; }
            = new Dictionary<string, StatePenaltyRule>();

        public ClimbTuning Climb { get; set; } = new ClimbTuning();
        public JumpTuning Jump { get; set; } = new JumpTuning();


        public StatePenaltyRule GetPenalty(string gaugeName)
        {
            if (Penalties != null && gaugeName != null
                && Penalties.TryGetValue(gaugeName, out StatePenaltyRule rule))
            {
                return rule;
            }

            return null;
        }
    }

    public class StatePenaltyRule
    {
        // Max penalty (0..1) when the gauge is empty
        public float Coef { get; set; }

        // Fraction (0..1) above which the gauge causes no penalty
        public float ComfortThreshold { get; set; } = 1f;
    }

    public class ClimbTuning
    {
        public float BaseRate { get; set; } = 0.7f;
        public float AgilityBonusCoef { get; set; } = 0.6f;
    }

    public class JumpTuning
    {
        public float BaseStaminaCost { get; set; } = 15f;
        public float AgilityReductionCoef { get; set; } = 0.5f;
        public float WeightPenaltyCost { get; set; } = 1f;
    }
}
