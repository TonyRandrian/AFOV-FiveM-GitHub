using metabolism.Shared;
using System.Collections.Generic;
using System.Linq;

namespace metabolism.Server.Domain
{
    public class InjuryStateResolver
    {
        public static InjuryState Resolve(float health, IEnumerable<InjuryThreshold> thresholds)
        {
            if (health <= 0)
                return InjuryState.DISABLED;

            InjuryThreshold match = thresholds
                .Where(t => t.State != InjuryState.DISABLED && health >= t.MinHealth)
                .FirstOrDefault();

            return match?.State ?? InjuryState.CRITICAL;
        }
    }
}
