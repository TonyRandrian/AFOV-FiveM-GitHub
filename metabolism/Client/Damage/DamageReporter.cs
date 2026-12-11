using CitizenFX.Core;
using metabolism.Client.Services;
using System;
using System.Collections.Generic;
using static CitizenFX.Core.Native.API;

namespace metabolism.Client.Damage
{
    // Catches the damage received by the local player and reports it to the server
    // (bone hit, amount, source). The native health is kept full: the real PV are on the server.
    public class DamageReporter
    {
        public void OnGameEventTriggered(string eventName, List<object> args)
        {
            if (eventName != "CEventNetworkEntityDamage")
                return;

            int victimHandle = Convert.ToInt32(args[0]);

            if (!DoesEntityExist(victimHandle) || !IsEntityAPed(victimHandle))
                return;

            if (victimHandle != Game.PlayerPed.Handle)
                return;

            SetEntityHealth(victimHandle, 10000);
            int boneId = 0;
            GetPedLastDamageBone(victimHandle, ref boneId);
            ClearPedLastDamageBone(victimHandle);

            int damageRaw = Convert.ToInt32(args[2]);
            float damageAmount = BitConverter.ToSingle(BitConverter.GetBytes(damageRaw), 0);
            DamageSource source = DamageService.GetDamageSource(args);

            if (damageAmount > 0)
            {
                BaseScript.TriggerServerEvent(Events.PLAYER_DAMAGED, boneId, damageAmount, (int)source);
                ClearEntityLastDamageEntity(victimHandle);
                ClearEntityLastWeaponDamage(victimHandle);
            }
        }
    }
}