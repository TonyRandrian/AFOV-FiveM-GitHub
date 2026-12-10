using CitizenFX.Core;
using metabolism.Server.Application.Interfaces;
using metabolism.Server.Application.Utils;
using metabolism.Server.Domain;
using metabolism.Shared;
using System;
using System.Linq;

namespace metabolism.Server.Application.Services
{
    public class GaugeService
    {
        private readonly PlayerRegistry _registry;
        private readonly IClientNotifier _notifier;
        private readonly RestrictionService _restrictions;
        private readonly AnimationService _animations;
        private readonly SleepEffectService _sleepEffects;
        private readonly MovementSpeedService _movementSpeed;
        private readonly FlyEffectService _flyEffects;
        private readonly NeedsAccidentService _needsAccidents;


        public GaugeService(
            PlayerRegistry registry,
            IClientNotifier notifier,
            RestrictionService restrictions,
            AnimationService animations,
            SleepEffectService sleepEffects,
            MovementSpeedService movementSpeed,
            FlyEffectService flyEffects,
            NeedsAccidentService needsAccidents)
        {
            _registry = registry;
            _notifier = notifier;
            _restrictions = restrictions;
            _animations = animations;
            _sleepEffects = sleepEffects;
            _movementSpeed = movementSpeed;
            _flyEffects = flyEffects;
            _needsAccidents = needsAccidents;
        }

        public void SetActivity(string handle, PlayerActivity activity)
        {
            if (_registry.TryGet(handle, out PlayerState state))
            {
                state.Activity = activity;
            }
        }

        public void Update(float deltaSeconds)
        {
            foreach (PlayerState state in _registry.Snapshot())
            {
                try
                {
                    if (state.Health.IsDead)
                        continue;

                    UpdateGauges(state, deltaSeconds);
                    _needsAccidents.Refresh(state);
                    _notifier.SendGauges(state);
                    _restrictions.Refresh(state);
                    _animations.Refresh(state);
                    _sleepEffects.Refresh(state);
                    _movementSpeed.Refresh(state);
                    _flyEffects.Refresh(state);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[Metabolism] Update failed for {state.Handle} : {ex}");
                }
            }
        }

        public static void UpdateGauges(PlayerState state, float deltaSeconds)
        {
            foreach (CharacterGaugeStatus gauge in state.Gauges)
            {
                GaugeVariationCondition condition = gauge.Definition.VariationCondition;

                if (condition == GaugeVariationCondition.CUSTOM)
                {
                    continue;
                }

                if (IsActive(condition, state.Activity))
                {
                    gauge.Drain(deltaSeconds);
                }
                else
                {
                    gauge.Regen(deltaSeconds);
                }
            }
        }

        private static bool IsActive(GaugeVariationCondition condition, PlayerActivity activity)
        {
            switch (condition)
            {
                case GaugeVariationCondition.ALWAYS:
                    return true;
                case GaugeVariationCondition.UNDERWATER:
                    return activity.HasFlag(PlayerActivity.Underwater);
                case GaugeVariationCondition.SPRINTING:
                    return activity.HasFlag(PlayerActivity.Sprinting);
                default:
                    return false;
            }
        }

        public void SetSleep(string handle, int value)
        {
            if (_registry.TryGet(handle, out PlayerState state))
            {
                foreach (CharacterGaugeStatus status in state.Gauges)
                {
                    if (status.Definition.Name == "Sleep")
                    {
                        status.Value = value;
                        break;
                    }
                }

                _notifier.SendGauges(state);
            }
        }

        // for test
        public void SetGauge(string handle, string name, float value)
        {
            if (!_registry.TryGet(handle, out PlayerState state))
                return;

            CharacterGaugeStatus gauge = state.Gauges
                .FirstOrDefault(g => string.Equals(g.Definition.Name, name, StringComparison.OrdinalIgnoreCase));

            if (gauge == null)
            {
                Debug.WriteLine($"[Metabolism] Unknown gauge : {name}");
                return;
            }

            gauge.Value = Math.Max(gauge.Definition.DefaultMinValue, Math.Min(gauge.Max, value));
            _notifier.SendGauges(state);
        }
    }
}
