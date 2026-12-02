using metabolism.Shared;

namespace metabolism.Server.Domain
{
    public class GaugeStateResolver
    {
        public static InjuryState Resolve(CharacterGaugeStatus gauge)
        {
            GaugeDefinition definition = gauge.Definition;

            if (gauge.Value <= 0)
                return InjuryState.DISABLED;

            if (gauge.Value <= definition.LowerCriticalThreshold)
                return InjuryState.CRITICAL;

            if (definition.UpperCriticalThreshold.HasValue
                && gauge.Value >= definition.UpperCriticalThreshold.Value)
                return InjuryState.CRITICAL;

            return InjuryState.HEALTHY;
        }
    }
}
