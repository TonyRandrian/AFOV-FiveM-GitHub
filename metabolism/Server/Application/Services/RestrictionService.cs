using metabolism.Server.Application.Interfaces;
using metabolism.Server.Application.Utils;
using metabolism.Server.Domain;
using metabolism.Shared;
using System.Collections.Generic;
using System.Linq;

namespace metabolism.Server.Application.Services
{
    public class RestrictionService
    {
        private readonly IClientNotifier _notifier;
        private readonly Dictionary<(BodyPartEnum, InjuryState), ActionRestriction> _bodyPartRules;
        private readonly Dictionary<(string, InjuryState), ActionRestriction> _gaugeRules;


        public RestrictionService(
            IClientNotifier notifier, 
            IRestrictionConfigProvider configProvider,
            IGaugeRestrictionConfigProvider gaugeConfigProvider)
        {
            _notifier = notifier;
            _bodyPartRules = configProvider.LoadRestrictionRules()
                .ToDictionary(rule => (rule.BodyPart, rule.State), rule => rule.Restrictions);
            _gaugeRules = gaugeConfigProvider.LoadGaugeRestrictionRules()
                .ToDictionary(rule => (rule.GaugeName, rule.State), rule => rule.Restrictions);
        }

        public void Refresh(PlayerState state)
        {
            ActionRestriction result = ActionRestriction.NONE;

            foreach (BodyPartCharacterStatus status in state.BodyPartsStatus)
            {
                InjuryState injuryState = status.GetInjuryState();

                if (_bodyPartRules.TryGetValue((status.BodyPart.BodyPart, injuryState), out ActionRestriction restriction))
                {
                    result |= restriction;
                }
            }

            foreach (CharacterGaugeStatus gauge in state.Gauges)
            {
                InjuryState gaugeState = gauge.GetInjuryState();

                if (_gaugeRules.TryGetValue((gauge.Definition.Name, gaugeState), out ActionRestriction restriction))
                {
                    result |= restriction;
                }
            }

            _notifier.SendRestrictions(state, result);
        }
    }
}
