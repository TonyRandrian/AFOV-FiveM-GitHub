using CitizenFX.Core;
using metabolism.Client.Services;
using metabolism.Shared;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using static CitizenFX.Core.Native.API;

namespace metabolism.Client
{
    public class ClientMain : BaseScript
    {

        private bool _isHudVisible = false;
        private bool _isAllHudVisible = true;
        private PlayerActivity _lastActivity = PlayerActivity.None;
        private ActionRestriction _restrictions = ActionRestriction.NONE;
        private string _currentClipset = null;
        private string _currentAnimationKey = string.Empty;
        private int _animationGeneration = 0;
        private bool _isHealMenuOpen = false;


        public ClientMain()
        {
            EventHandlers[Events.UPDATE_STATE] +=
                new Action<string>(OnStateUpdated);
            EventHandlers[Events.GAME_EVENT_TRIGGERED] +=
                new Action<string, List<object>>(OnGameEventTriggered);
            EventHandlers[Events.UPDATE_BODY_PART] +=
                new Action<string>(OnBodyPartUpdated);
            EventHandlers[Events.PLAYER_SPAWNED] +=
                new Action<IDictionary<string, object>>(OnPlayerSpawned);
            EventHandlers[Events.PLAYER_DIED] +=
                new Action(OnPlayerDied);
            EventHandlers[Events.UPDATE_RESTRICTIONS] +=
                new Action<int>(OnRestrictionsUpdated);
            EventHandlers[Events.UPDATE_MOVEMENT_CLIPSET] +=
                new Action<string>(OnMovementClipsetUpdated);
            EventHandlers[Events.UPDATE_ANIMATION] +=
                new Action<string, string, string, string, string, int>(OnAnimationUpdated);
            EventHandlers[Events.UPDATE_CONSUMABLES] +=
                new Action<string>(OnConsumablesUpdated);

            RegisterNuiCallbackType("useConsumable");
            RegisterNuiCallbackType("closeHealMenu");

            EventHandlers["__cfx_nui:useConsumable"] +=
                new Action<IDictionary<string, object>, CallbackDelegate>(OnNuiUseConsumable);
            EventHandlers["__cfx_nui:closeHealMenu"] +=
                new Action<IDictionary<string, object>, CallbackDelegate>(OnNuiCloseHealMenu);

            RegisterCommand("heal", new Action(ToggleHealMenu), false);
            RegisterKeyMapping("heal", "Open healing menu", "keyboard", "G");

            RegisterCommand("giveconsumable", new Action<string, List<object>, string>((source, args, raw) =>
            {
                if (args.Count < 1)
                    return;

                string consumableId = args[0].ToString();
                int quantity = args.Count > 1 ? Convert.ToInt32(args[1]) : 1;

                TriggerServerEvent(Events.GIVE_CONSUMABLE, consumableId, quantity);
            }), false);
        }

        private void ToggleHealMenu()
        {
            Debug.WriteLine("Toggle Heal Menu activated");
            _isHealMenuOpen = !_isHealMenuOpen;
            SetNuiFocus(_isHealMenuOpen, _isHealMenuOpen);
            SendNuiMessage("{\"action\":\"toggleHealMenu\",\"value\":" + (_isHealMenuOpen ? "true" : "false") + "}");
        }

        private void OnConsumablesUpdated(string consumablesJson)
        {
            SendNuiMessage("{\"action\":\"updateConsumables\", \"value\":" + consumablesJson + "}");
        }

        private void OnNuiUseConsumable(IDictionary<string, object> data, CallbackDelegate callback)
        {
            string consumableId = data["consumableId"].ToString();
            string targetZone = data["targetZone"].ToString();

            TriggerServerEvent(Events.USE_CONSUMABLE, consumableId, targetZone);

            callback(new { ok = true });
        }

        private void OnNuiCloseHealMenu(IDictionary<string, object> data, CallbackDelegate callback)
        {
            _isHealMenuOpen = false;
            SetNuiFocus(false, false);
            callback(new { ok = true });
        }

        private void EnablePvP()
        {
            NetworkSetFriendlyFireOption(true);
            SetCanAttackFriendly(PlayerPedId(), true, false);
        }

        private void OnRestrictionsUpdated(int restrictions)
        {
            _restrictions = (ActionRestriction)restrictions;
        }

        private async void OnAnimationUpdated(
            string dictionary,
            string animation,
            string enterAnimation,
            string exitAnimation,
            string playbackType,
            int interval)
        {
            string animationName = !string.IsNullOrEmpty(animation)
                ? animation
                : enterAnimation;

            string key = $"{dictionary}:{animationName}:{exitAnimation}:{playbackType}:{interval}";

            if (key == _currentAnimationKey)
                return;

            int generation = ++_animationGeneration;
            int ped = PlayerPedId();

            ClearPedSecondaryTask(ped);
            _currentAnimationKey = key;

            if (string.IsNullOrEmpty(dictionary))
            {
                _currentAnimationKey = string.Empty;
                return;
            }

            RequestAnimDict(dictionary);

            int attempts = 0;

            while (!HasAnimDictLoaded(dictionary) && attempts < 100)
            {
                await Delay(10);
                attempts++;
            }

            if (generation != _animationGeneration)
                return;

            if (!HasAnimDictLoaded(dictionary))
            {
                Debug.WriteLine($"[Metabolism] Animation dictionary not loaded: {dictionary}");
                _currentAnimationKey = string.Empty;
                return;
            }

            ped = PlayerPedId();

            if (playbackType == "PERMANENT")
            {
                TaskPlayAnim(
                    ped, dictionary, animationName,
                    8f, -8f, -1, 1, 0f,
                    false, false, false
                );
            }
            else if (playbackType == "PERIODIC")
            {
                _ = RunPeriodicAnimation(
                    generation,
                    dictionary,
                    animation,
                    enterAnimation,
                    exitAnimation,
                    interval
                );
            }
        }


        private async Task RunPeriodicAnimation(
            int generation,
            string dictionary,
            string animation,
            string enterAnimation,
            string exitAnimation,
            int interval)
        {
            int ped = PlayerPedId();

            while (generation == _animationGeneration)
            {
                if (!string.IsNullOrEmpty(enterAnimation))
                {
                    await PlayAndWaitAnimation(
                        ped, dictionary, enterAnimation, generation
                    );
                }

                if (generation != _animationGeneration)
                    break;

                if (!string.IsNullOrEmpty(exitAnimation))
                {
                    await PlayAndWaitAnimation(
                        ped, dictionary, exitAnimation, generation
                    );
                }

                if (generation != _animationGeneration)
                    break;

                if (!string.IsNullOrEmpty(animation))
                {
                    await PlayAndWaitAnimation(
                        ped, dictionary, animation, generation
                    );
                }

                if (generation != _animationGeneration)
                    break;

                await Delay(Math.Max(interval, 1) * 1000);
            }
        }


        private async Task PlayAndWaitAnimation(
            int ped,
            string dictionary,
            string animation,
            int generation)
        {
            TaskPlayAnim(
                ped,
                dictionary,
                animation,
                8f,
                -8f,
                -1,
                0,
                0f,
                false,
                false,
                false
            );

            while (generation == _animationGeneration
                && IsEntityPlayingAnim(ped, dictionary, animation, 3))
            {
                await Delay(100);
            }
        }

        private async void OnMovementClipsetUpdated(string clipset)
        {
            if (clipset == _currentClipset)
                return;

            int ped = PlayerPedId();

            if (string.IsNullOrEmpty(clipset))
            {
                ResetPedMovementClipset(ped, 0f);
            }
            else
            {
                RequestClipSet(clipset);

                int attempts = 0;
                while (!HasClipSetLoaded(clipset) && attempts < 100)
                {
                    await Delay(10);
                    attempts++;
                }

                if (HasClipSetLoaded(clipset))
                {
                    SetPedMovementClipset(ped, clipset, 1f);
                }
            }

            _currentClipset = clipset;
        }

        private void OnPlayerDied()
        {
            int playerPed = Game.PlayerPed.Handle;
            SetEntityHealth(playerPed, 0);
            Debug.WriteLine("[Metabolism] Player died.");
        }

        private async void OnPlayerSpawned(IDictionary<string, object> infos)
        {
            await Delay(500);

            EnablePvP();
            int ped = Game.PlayerPed.Handle;

            SetEntityMaxHealth(ped, 10000);
            SetEntityHealth(ped, 10000);
            SetPedSuffersCriticalHits(ped, true);

            TriggerServerEvent(Events.PLAYER_RESPAWNED);
        }

        private void OnBodyPartUpdated(string bodyPartJson)
        {
            SendNuiMessage("{\"action\":\"updateBodyParts\", \"value\":" + bodyPartJson + "}");
        }

        private void OnStateUpdated(string gaugesJson)
        {
            SendNuiMessage("{\"action\":\"updateState\", \"value\":" + gaugesJson + "}");
        }

        private void OnGameEventTriggered(string eventName, List<object> args)
        {
            if (eventName == "CEventNetworkEntityDamage")
            {
                int victimHandle = Convert.ToInt32(args[0]);

                if (DoesEntityExist(victimHandle) && IsEntityAPed(victimHandle))
                {
                    if (victimHandle == Game.PlayerPed.Handle)
                    {
                        SetEntityHealth(victimHandle, 10000);
                        int boneId = 0;
                        GetPedLastDamageBone(victimHandle, ref boneId);
                        ClearPedLastDamageBone(victimHandle);

                        int damageRaw = Convert.ToInt32(args[2]);
                        float damageAmount = BitConverter.ToSingle(BitConverter.GetBytes(damageRaw), 0);
                        DamageSource source = DamageService.GetDamageSource(args);

                        if (damageAmount > 0)
                        {
                            TriggerServerEvent(Events.PLAYER_DAMAGED, boneId, damageAmount, (int)source);
                            ClearEntityLastDamageEntity(victimHandle);
                            ClearEntityLastWeaponDamage(victimHandle);
                        }
                    }
                }
            }
        }

        [Tick]
        public Task OnRestrictionsTick()
        {
            int ped = PlayerPedId();

            if (_restrictions.HasFlag(ActionRestriction.NO_SPRINT))
            {
                DisableControlAction(0, 21, true);
            }

            if (_restrictions.HasFlag(ActionRestriction.NO_JUMP))
                DisableControlAction(0, 22, true);

            if (_restrictions.HasFlag(ActionRestriction.NO_WALK))
            {
                DisableControlAction(0, 30, true);
                DisableControlAction(0, 31, true);
            }

            if (_restrictions.HasFlag(ActionRestriction.NO_AIM))
                DisableControlAction(0, 25, true);

            if (_restrictions.HasFlag(ActionRestriction.NO_FIRE))
            {
                DisableControlAction(0, 24, true);
                DisableControlAction(0, 257, true);
            }

            if (_restrictions.HasFlag(ActionRestriction.SLOW_MOVEMENT))
            {
                SetPedMoveRateOverride(ped, 0.75f);
            }

            return Task.FromResult(0);
        }

        [Tick]
        public Task OnHudTick()
        {
            bool shouldShow = !(IsPauseMenuActive()
                || IsWarningMessageActive()
                || IsCutsceneActive()
                || GetIsLoadingScreenActive());

            if (shouldShow != _isAllHudVisible)
            {
                SetAllHudVisible(shouldShow);
            }

            if (IsControlJustPressed(0, 311))
            {
                SetHudVisible(!_isHudVisible);
            }

            return Task.FromResult(0);
        }

        [Tick]
        public async Task OnActivityTick()
        {
            await Delay(100);

            // disable stamina consumption
            RestorePlayerStamina(Game.Player.Handle, 1.0f);

            int ped = PlayerPedId();
            PlayerActivity current = PlayerActivity.None;

            if (IsPedSwimmingUnderWater(ped))
            {
                current |= PlayerActivity.Underwater;
            }

            if (IsPedSprinting(ped))
            {
                current |= PlayerActivity.Sprinting;
            }

            if (current != _lastActivity)
            {
                _lastActivity = current;
                TriggerServerEvent(Events.PLAYER_ACTIVITY_CHANGED, (int)current);
            }
        }

        private void SetHudVisible(bool visible)
        {
            _isHudVisible = visible;
            string json = "{\"action\":\"setHudVisible\",\"value\":" + (visible ? "true" : "false") + "}";
            SendNuiMessage(json);
        }

        private void SetAllHudVisible(bool visible)
        {
            _isAllHudVisible = visible;
            string json = "{\"action\":\"setAllHudVisible\",\"value\":" + (visible ? "true" : "false") + "}";
            SendNuiMessage(json);
        }
    }
}
