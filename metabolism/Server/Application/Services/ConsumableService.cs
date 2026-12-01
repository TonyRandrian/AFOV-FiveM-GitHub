using metabolism.Server.Application.Interfaces;
using metabolism.Server.Application.Utils;
using metabolism.Server.Domain;
using System.Collections.Generic;
using System.Linq;

namespace metabolism.Server.Application.Services
{
    public class ConsumableService
    {
        private readonly PlayerRegistry _registry;
        private readonly IClientNotifier _notifier;
        private readonly RestrictionService _restrictions;
        private readonly AnimationService _animations;
        private readonly Dictionary<string, ConsumableDefinition> _definitions;


        public ConsumableService(
            PlayerRegistry registry,
            IClientNotifier notifier,
            RestrictionService restrictions,
            AnimationService animations,
            IConsumableConfigProvider configProvider
            )
        {
            _registry = registry;
            _notifier = notifier;
            _restrictions = restrictions;
            _animations = animations;

            _definitions = configProvider.LoadConsumables()
                .ToDictionary(def => def.Id);
        }

        public void GiveConsumable(string handle, string consumableId, int quantity)
        {
            if (quantity <= 0 || !_definitions.ContainsKey(consumableId))
                return;

            if (!_registry.TryGet(handle, out PlayerState state))
                return;

            state.Consumables.TryGetValue(consumableId, out int current);
            state.Consumables[consumableId] = current + quantity;

            _notifier.SendConsumables(state, BuildInventory(state));
        }

        public void UseConsumable(string handle, string consumableId, BodyPartEnum targetZone)
        {
            if (!_definitions.TryGetValue(consumableId, out ConsumableDefinition definition))
                return;

            if (!_registry.TryGet(handle, out PlayerState state))
                return;

            if (state.Health.IsDead)
                return;

            if (!state.Consumables.TryGetValue(consumableId, out int quantity) || quantity <= 0)
                return;

            BodyPartCharacterStatus status = state.BodyPartsStatus
                .FirstOrDefault(s => s.BodyPart.BodyPart == targetZone);

            bool globalFull = state.Health.Health >= state.Health.MaxHealth;
            bool zoneFull = status == null || status.Health >= status.BodyPart.MaxHealth;

            // nothing to heal
            if (globalFull && zoneFull)
                return;

            state.Consumables[consumableId] = quantity - 1;

            state.Health.Heal(definition.GlobalHealAmount);
            status?.Heal(definition.ZoneHealAmount);

            _notifier.SendBodyParts(state);
            _notifier.SendConsumables(state, BuildInventory(state));
            _restrictions.Refresh(state);
            _animations.Refresh(state);
        }

        private List<ConsumableStateDto> BuildInventory(PlayerState state)
        {
            return _definitions.Values
                .Select(def => new ConsumableStateDto
                {
                    Id = def.Id,
                    Name = def.Name,
                    Icon = def.Icon,
                    Quantity = state.Consumables.TryGetValue(def.Id, out int qty) ? qty : 0
                })
                .ToList();
        }
    }
}
