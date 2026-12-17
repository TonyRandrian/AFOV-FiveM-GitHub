using metabolism.Server.Application.Utils;
using metabolism.Server.Domain;
using metabolism.Shared;
using System.Collections.Generic;

namespace metabolism.Server.Application.Interfaces
{
    public interface IClientNotifier
    {
        void SendGauges(PlayerState state);
        void SendBodyParts(PlayerState state);
        void SendPlayerDeath(PlayerState state);
        void SendRestrictions(PlayerState state, ActionRestriction restrictions);
        void SendMovementClipset(PlayerState state, string clipset);
        void SendAnimation(PlayerState state, AnimationRule animation);
        void SendConsumables(PlayerState state, IReadOnlyList<ConsumableStateDto> items);
        void SendSleepEffect(PlayerState state, float intensity);
        void SendMovementSpeed(PlayerState state, float multiplier);
        void SendFlyEffect(PlayerState state, float intensity);
        void BroadcastNeedsAccident(PlayerState state);
        void SendTemperatureEffect(PlayerState state, float shiver, float blur);
    }
}
