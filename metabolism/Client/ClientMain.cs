using CitizenFX.Core;
using metabolism.Client.Animations;
using metabolism.Client.Character;
using metabolism.Client.Commands;
using metabolism.Client.Damage;
using metabolism.Client.Effects;
using metabolism.Client.Hud;
using metabolism.Client.Movement;
using System;
using System.Collections.Generic;
using static CitizenFX.Core.Native.API;

namespace metabolism.Client
{
    // Entry point of the client script: creates the services and connects them
    // to the server events, the NUI callbacks, the commands and the ticks.
    // The logic itself lives in the services.
    public class ClientMain : BaseScript
    {
        public ClientMain()
        {
            AnimationGuard animationGuard = new AnimationGuard();

            HudService hud = new HudService();
            HealMenuService healMenu = new HealMenuService();
            MovementService movement = new MovementService();
            InjuryAnimationService injuryAnimations = new InjuryAnimationService(animationGuard);
            ScreenBlurService screenBlur = new ScreenBlurService();
            SleepEffectService sleepEffect = new SleepEffectService(screenBlur);
            TemperatureEffectService temperatureEffect = new TemperatureEffectService(animationGuard, injuryAnimations, screenBlur);
            FlyEffectService flyEffect = new FlyEffectService();
            NeedsAccidentService needsAccident = new NeedsAccidentService(animationGuard);
            PlayerLifeService playerLife = new PlayerLifeService(
                injuryAnimations, movement, sleepEffect, flyEffect, temperatureEffect, screenBlur);
            ActivityService activity = new ActivityService();
            DamageReporter damageReporter = new DamageReporter();

            // ---- server / game events ----
            EventHandlers[Events.UPDATE_STATE] +=
                new Action<string>(hud.OnStateUpdated);
            EventHandlers[Events.UPDATE_BODY_PART] +=
                new Action<string>(hud.OnBodyPartUpdated);
            EventHandlers[Events.GAME_EVENT_TRIGGERED] +=
                new Action<string, List<object>>(damageReporter.OnGameEventTriggered);
            EventHandlers[Events.PLAYER_SPAWNED] +=
                new Action<IDictionary<string, object>>(playerLife.OnPlayerSpawned);
            EventHandlers[Events.PLAYER_DIED] +=
                new Action(playerLife.OnPlayerDied);
            EventHandlers[Events.UPDATE_RESTRICTIONS] +=
                new Action<int>(movement.OnRestrictionsUpdated);
            EventHandlers[Events.UPDATE_MOVEMENT_CLIPSET] +=
                new Action<string>(movement.OnMovementClipsetUpdated);
            EventHandlers[Events.UPDATE_MOVEMENT_SPEED] +=
                new Action<float>(movement.OnMovementSpeedUpdated);
            EventHandlers[Events.UPDATE_ANIMATION] +=
                new Action<string, string, string, string, string, int>(injuryAnimations.OnAnimationUpdated);
            EventHandlers[Events.UPDATE_CONSUMABLES] +=
                new Action<string>(healMenu.OnConsumablesUpdated);
            EventHandlers[Events.UPDATE_SLEEP_EFFECT] +=
                new Action<float>(sleepEffect.OnSleepEffectUpdated);
            EventHandlers[Events.UPDATE_FLY_EFFECT] +=
                new Action<float>(flyEffect.OnFlyEffectUpdated);
            EventHandlers[Events.NEEDS_ACCIDENT] +=
                new Action<string>(needsAccident.OnNeedsAccident);
            EventHandlers[Events.UPDATE_TEMPERATURE_EFFECT] +=
                new Action<float, float>(temperatureEffect.OnTemperatureEffectUpdated);

            // ---- NUI callbacks ----
            RegisterNuiCallbackType("useConsumable");
            RegisterNuiCallbackType("closeHealMenu");
            RegisterNuiCallbackType("playSound");

            EventHandlers["__cfx_nui:useConsumable"] +=
                new Action<IDictionary<string, object>, CallbackDelegate>(healMenu.OnNuiUseConsumable);
            EventHandlers["__cfx_nui:closeHealMenu"] +=
                new Action<IDictionary<string, object>, CallbackDelegate>(healMenu.OnNuiClose);
            EventHandlers["__cfx_nui:playSound"] +=
                new Action<IDictionary<string, object>, CallbackDelegate>(healMenu.OnNuiPlaySound);

            // ---- commands ----
            RegisterCommand("heal", new Action(healMenu.Toggle), false);
            RegisterKeyMapping("heal", "Open healing menu", "keyboard", "G");
            TestCommands.Register();

            // ---- ticks ----
            Tick += movement.OnTick;
            Tick += hud.OnTick;
            Tick += injuryAnimations.OnTick;
            Tick += activity.OnTick;
            Tick += screenBlur.OnTick;
            Tick += temperatureEffect.OnTick;
            Tick += flyEffect.OnTick;
            Tick += needsAccident.OnWetnessTick;
        }
    }
}