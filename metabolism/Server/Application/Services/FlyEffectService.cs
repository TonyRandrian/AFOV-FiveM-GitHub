using metabolism.Server.Application.Interfaces;
using metabolism.Server.Application.Utils;
using metabolism.Server.Domain;
using System.Linq;

namespace metabolism.Server.Application.Services
{
    public class FlyEffectService
    {
        private const string HygieneGaugeName = "Hygiene";
        private readonly IClientNotifier _notifier;


        public FlyEffectService(IClientNotifier notifier)
        {
            _notifier = notifier;
        }

        public void Refresh(PlayerState state)
        {
            CharacterGaugeStatus hygiene = state.Gauges
                .FirstOrDefault(g => g.Definition.Name == HygieneGaugeName);

            if (hygiene == null)
                return;

            float intensity = FlyEffectResolver.Resolve(hygiene);
            _notifier.SendFlyEffect(state, intensity);
        }
    }
}
