using metabolism.Server.Application.Interfaces;
using metabolism.Server.Application.Utils;
using metabolism.Server.Domain;
using System;
using System.Linq;

namespace metabolism.Server.Application.Services
{
    public class TemperatureEffectService
    {
        private const string TemperatureGaugeName = "Temperature";
        private const string ThirstGaugeName = "Thirst";
        private const int NoBone = 0;
        private readonly PlayerRegistry _registry;
        private readonly IClientNotifier _notifier;
        private readonly BodyPartService _bodyParts;
        private readonly TemperatureEffectsSettings _effects;


        public TemperatureEffectService(
            PlayerRegistry registry,
            IClientNotifier notifier,
            BodyPartService bodyParts,
            IBodyTemperatureConfigProvider configProvider)
        {
            _registry = registry;
            _notifier = notifier;
            _bodyParts = bodyParts;
            _effects = configProvider.LoadBodyTemperatureSettings().Effects;
        }

        public void Update(float deltaSeconds)
        {
            foreach (PlayerState state in _registry.Snapshot())
            {
                if (state.Health.IsDead)
                    continue;

                CharacterGaugeStatus body = state.Gauges
                    .FirstOrDefault(g => g.Definition.Name == TemperatureGaugeName);

                if (body == null)
                    continue;

                Apply(state, body.Value, deltaSeconds);
            }
        }

        private void Apply(PlayerState state, float celsius, float deltaSeconds)
        {
            /// sent to the player by MovementSpeedService, with the hunger / thirst / sleep penalties
            state.TemperatureSpeedMultiplier = 1f - _effects.Slowdown.Resolve(celsius);

            /// extra thirst: the gauge drains as if more time had passed
            float extraThirst = _effects.Thirst.Resolve(celsius);

            if (extraThirst > 0f)
            {
                CharacterGaugeStatus thirst = state.Gauges
                    .FirstOrDefault(g => g.Definition.Name == ThirstGaugeName);

                thirst?.Drain(deltaSeconds * extraThirst);
            }

            _notifier.SendTemperatureEffect(
                state,
                _effects.Shiver.Resolve(celsius),
                _effects.Blur.Resolve(celsius));

            /// last: the player may die here, and his death resets the effects on his screen
            float damagePerSecond = _effects.ColdDamage.Resolve(celsius) +
                _effects.HeatDamage.Resolve(celsius);

            _bodyParts.ApplyDamage(
                state.Handle,
                NoBone,
                damagePerSecond * deltaSeconds,
                DamageSource.ENVIRONMENT);
        }
    }
}
