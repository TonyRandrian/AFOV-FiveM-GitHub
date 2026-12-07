using metabolism.Server.Application.Interfaces;
using metabolism.Server.Application.Utils;
using metabolism.Server.Domain;
using System.Linq;

namespace metabolism.Server.Application.Services
{
    public class SleepEffectService
    {
        private const string SleepGaugeName = "Sleep";
        private readonly IClientNotifier _notifier;


        public SleepEffectService(IClientNotifier notifier)
        {
            _notifier = notifier;
        }

        public void Refresh(PlayerState state)
        {
            CharacterGaugeStatus sleep = state.Gauges
                .FirstOrDefault(g => g.Definition.Name == SleepGaugeName);

            if (sleep == null)
                return;

            float intensity = SleepEffectResolver.Resolve(sleep);

            if (sleep.Value <= sleep.Definition.LowerCriticalThreshold)
                _notifier.SendRestrictions(state, Shared.ActionRestriction.SLOW_MOVEMENT);
            
            _notifier.SendSleepEffect(state, intensity);
        }
    }
}
