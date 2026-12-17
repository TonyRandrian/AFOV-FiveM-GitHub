using CitizenFX.Core;
using metabolism.Client.Animations;
using metabolism.Client.Effects;
using metabolism.Client.Movement;
using System.Collections.Generic;
using System.Threading.Tasks;
using static CitizenFX.Core.Native.API;

namespace metabolism.Client.Character
{
    // Death and respawn: resets the effects and prepares the ped (native health, drowning, PvP)
    public class PlayerLifeService
    {
        private const int DrownDeathDurationMs = 3000;

        private readonly InjuryAnimationService _injuryAnimations;
        private readonly MovementService _movement;
        private readonly SleepEffectService _sleepEffect;
        private readonly FlyEffectService _flyEffect;
        private readonly TemperatureEffectService _temperatureEffect;
        private readonly ScreenBlurService _screenBlur;


        public PlayerLifeService(
            InjuryAnimationService injuryAnimations,
            MovementService movement,
            SleepEffectService sleepEffect,
            FlyEffectService flyEffect,
            TemperatureEffectService temperatureEffect,
            ScreenBlurService screenBlur)
        {
            _injuryAnimations = injuryAnimations;
            _movement = movement;
            _sleepEffect = sleepEffect;
            _flyEffect = flyEffect;
            _temperatureEffect = temperatureEffect;
            _screenBlur = screenBlur;
        }

        public async void OnPlayerDied()
        {
            int ped = Game.PlayerPed.Handle;

            ResetEffects();

            if (IsEntityInWater(ped))
            {
                await PlayDrowningDeath(ped);
            }
            else
            {
                SetEntityHealth(ped, 0);
            }

            Debug.WriteLine("[Metabolism] Player died.");
        }

        public async void OnPlayerSpawned(IDictionary<string, object> infos)
        {
            int ped = Game.PlayerPed.Handle;
            ResetEffects();
            ClearPedTasksImmediately(ped);
            ResetPedMovementClipset(ped, 0f);

            await BaseScript.Delay(500);

            EnablePvP();

            // the native health stays very high: the real PV are handled by the server
            SetEntityMaxHealth(ped, 10000);
            SetEntityHealth(ped, 10000);
            SetPedSuffersCriticalHits(ped, true);

            // disable native drowning death
            SetPedDiesInWater(ped, false);
            SetPedDiesInSinkingVehicle(ped, false);
            SetPedMaxTimeUnderwater(ped, 999999f);
            SetPedMaxTimeInWater(ped, 999999f);

            BaseScript.TriggerServerEvent(Events.PLAYER_RESPAWNED);
        }

        private void ResetEffects()
        {
            _injuryAnimations.Reset();
            _movement.ResetClipset();
            _sleepEffect.Reset();
            _flyEffect.Reset();
            _temperatureEffect.Reset();
            _screenBlur.Reset();
        }

        private async Task PlayDrowningDeath(int ped)
        {
            SetEntityHealth(ped, GetEntityMaxHealth(ped));

            SetPedCanRagdoll(ped, true);
            SetPedToRagdoll(ped, DrownDeathDurationMs, DrownDeathDurationMs, 0, true, true, false);

            await BaseScript.Delay(DrownDeathDurationMs);

            SetEntityHealth(ped, 0);
        }

        private void EnablePvP()
        {
            NetworkSetFriendlyFireOption(true);
            SetCanAttackFriendly(PlayerPedId(), true, false);
        }
    }
}