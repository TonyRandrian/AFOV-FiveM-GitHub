using metabolism.Server.Application.Interfaces;
using metabolism.Server.Application.Utils;
using metabolism.Server.Domain;
using System;
using System.Linq;

namespace metabolism.Server.Application.Services
{
    public class MobilityService
    {
        private readonly PlayerRegistry _registry;
        private readonly IClientNotifier _notifier;
        private readonly MobilityTuning _tuning;


        public MobilityService(
            PlayerRegistry registry,
            IClientNotifier notifier,
            IMobilityConfigProvider configProvider
            )
        {
            _registry = registry;
            _notifier = notifier;
            _tuning = configProvider.LoadTuning();
        }

        public void Refresh(PlayerState state)
        {
            CharacterCharacteristic speed = Find(state, CharacteristicNames.Speed);
            CharacterCharacteristic maxLoad = Find(state, CharacteristicNames.MaxLoad);
            CharacterCharacteristic weight = Find(state, CharacteristicNames.Weight);

            if (speed == null || maxLoad == null)
                return;

            MobilityResult result = MobilityResolver.ResolveSpeedAndLoad(
                state.Gauges, speed, maxLoad, weight, _tuning);

            speed.ActualValue = result.SpeedActual;
            maxLoad.ActualValue = result.MaxLoadActual;

            float ratio = speed.MaxValue > 0f ? result.SpeedActual / speed.MaxValue : 1f;
            _notifier.SendMobility(state, ratio, result.Overloaded);
        }

        public void HandleJump(string handle)
        {
            if (!_registry.TryGet(handle, out PlayerState state))
                return;

            CharacterCharacteristic agility = Find(state, CharacteristicNames.Agility);
            CharacterCharacteristic maxLoad = Find(state, CharacteristicNames.MaxLoad);
            CharacterCharacteristic weight = Find(state, CharacteristicNames.Weight);

            if (agility == null || maxLoad == null)
                return;

            float agilityActual = MobilityResolver.ResolveAgility(state.Gauges, agility, maxLoad, weight, _tuning);
            float maxLoadActual = MobilityResolver.ResolveMaxLoadActual(state.Gauges, maxLoad, _tuning);
            float weightVal = weight?.ActualValue ?? 0f;

            float cost = MobilityResolver.ResolveJumpStaminaCost(
                agilityActual, agility.MaxValue, weightVal, maxLoadActual, _tuning);

            CharacterGaugeStatus stamina = state.Gauges
                .FirstOrDefault(g => g.Definition.Name == GaugeNames.Stamina);

            if (stamina == null)
                return;

            stamina.Value = Math.Max(stamina.Definition.DefaultMinValue, stamina.Value - cost);
            _notifier.SendGauges(state);
        }

        public void HandleClimbStart(string handle)
        {
            if (!_registry.TryGet(handle, out PlayerState state))
                return;

            CharacterCharacteristic agility = Find(state, CharacteristicNames.Agility);
            CharacterCharacteristic maxLoad = Find(state, CharacteristicNames.MaxLoad);
            CharacterCharacteristic weight = Find(state, CharacteristicNames.Weight);

            if (agility == null)
                return;

            float agilityActual = MobilityResolver.ResolveAgility(state.Gauges, agility, maxLoad, weight, _tuning);
            float animRate = MobilityResolver.ResolveClimbAnimRate(agilityActual, agility.MaxValue, _tuning);

            _notifier.SendClimbRate(state, animRate);
        }

        public void SetWeight(string handle, float value)
        {
            if (!_registry.TryGet(handle, out PlayerState state))
                return;

            CharacterCharacteristic weight = Find(state, CharacteristicNames.Weight);
            if (weight == null)
                return;

            weight.ActualValue = Math.Max(0f, value);
        }

        private static CharacterCharacteristic Find(PlayerState state, string name)
        {
            return state.Characteristics
                .FirstOrDefault(c => c.Characteristic != null && c.Characteristic.Name == name);
        }

        // Debug / test: set any characteristic's actual value by name (case-insensitive).
        public bool SetCharacteristic(string handle, string name, float value)
        {
            if (!_registry.TryGet(handle, out PlayerState state))
                return false;

            CharacterCharacteristic characteristic = state.Characteristics
                .FirstOrDefault(c => c.Characteristic != null
                    && string.Equals(c.Characteristic.Name, name, StringComparison.OrdinalIgnoreCase));

            if (characteristic == null)
                return false;

            characteristic.ActualValue = Math.Max(0f, value);
            return true;
        }
    }
}
