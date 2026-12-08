using CitizenFX.Core;
using metabolism.Server.Application.Services;
using metabolism.Server.Domain;
using metabolism.Shared;
using System;

namespace metabolism.Server.Application.Handlers
{
    public class PlayerEventsHandler
    {
        private readonly PlayerSessionService _sessions;
        private readonly GaugeService _gauges;
        private readonly BodyPartService _bodyParts;
        private readonly ConsumableService _consumables;
        private readonly MobilityService _mobility;


        public PlayerEventsHandler(
            PlayerSessionService sessions,
            GaugeService gauges,
            BodyPartService bodyParts,
            ConsumableService consumables,
            MobilityService mobility)
        {
            _sessions = sessions;
            _gauges = gauges;
            _bodyParts = bodyParts;
            _consumables = consumables;
            _mobility = mobility;
        }

        public void OnJoined([FromSource] Player player)
        {
            _sessions.RegisterPlayer(player);
        }

        public void OnDropped([FromSource] Player player)
        {
            _sessions.UnregisterPlayer(player.Handle);
        }

        public void OnActivityChanged([FromSource] Player player, int activity)
        {
            int allowed = (int)(PlayerActivity.Underwater | PlayerActivity.Sprinting);
            _gauges.SetActivity(player.Handle, (PlayerActivity)(activity & allowed));
        }

        public void OnPlayerDamaged([FromSource] Player player, int boneId, float damageAmount, int source)
        {
            _bodyParts.ApplyDamage(player.Handle, boneId, damageAmount, (DamageSource)source);
        }

        public void OnPlayerRespawned([FromSource] Player player)
        {
            _bodyParts.RevivePlayer(player.Handle);
        }

        public void OnUseConsumable([FromSource] Player player, string consumableId, string targetZone)
        {
            if (!Enum.TryParse(targetZone, true, out BodyPartEnum zone))
                return;

            _consumables.UseConsumable(player.Handle, consumableId, zone);
        }

        public void OnGiveConsumable([FromSource] Player player, string consumableId, int quantity)
        {
            _consumables.GiveConsumable(player.Handle, consumableId, quantity);
        }

        public void SetSleep([FromSource] Player player, int value)
        {
            _gauges.SetSleep(player.Handle, value);
        }

        public void SetWeight([FromSource] Player player, float value)
        {
            _mobility.SetWeight(player.Handle, value);
        }

        public void OnPlayerJumped([FromSource] Player player)
        {
            _mobility.HandleJump(player.Handle);
        }

        public void OnPlayerClimbStarted([FromSource] Player player)
        {
            _mobility.HandleClimbStart(player.Handle);
        }

        public void SetStat([FromSource] Player player, string name, float value)
        {
            // try a gauge first (Sleep, Hunger, Thirst, Stamina...), then a characteristic
            if (!_gauges.SetGauge(player.Handle, name, value))
                _mobility.SetCharacteristic(player.Handle, name, value);
        }
    }
}
