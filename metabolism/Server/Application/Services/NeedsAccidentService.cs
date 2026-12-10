using metabolism.Server.Application.Interfaces;
using metabolism.Server.Application.Utils;
using metabolism.Server.Domain;
using System;
using System.Diagnostics;
using System.Linq;

namespace metabolism.Server.Application.Services
{
    public class NeedsAccidentService
    {
        private const string NeedsGaugeName = "Needs";
        private const string HygieneGaugeName = "Hygiene";
        private const float HygienePenalty = 80f;
        private readonly IClientNotifier _notifier;


        public NeedsAccidentService(IClientNotifier notifier)
        {
            _notifier = notifier;
        }

        public void Refresh(PlayerState state)
        {
            CharacterGaugeStatus needs = state.Gauges
                .FirstOrDefault(g => g.Definition.Name == NeedsGaugeName);

            if (needs == null || needs.Value > needs.Definition.DefaultMinValue)
                return;

            needs.Value = needs.Max;

            CharacterGaugeStatus hygiene = state.Gauges
                .FirstOrDefault(g => g.Definition.Name == HygieneGaugeName);

            if (hygiene != null)
                hygiene.Value = Math.Max(hygiene.Definition.DefaultMinValue, hygiene.Value - HygienePenalty);

            _notifier.BroadcastNeedsAccident(state);
            Debug.WriteLine($"[Metabolism] Needs accident : {state.Character.Nickname}");
        }
    }
}
