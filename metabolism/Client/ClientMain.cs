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
        private string _pendingDictionary = string.Empty;
        private string _pendingAnimation = string.Empty;
        private string _pendingEnterAnimation = string.Empty;
        private string _pendingExitAnimation = string.Empty;
        private string _pendingPlaybackType = string.Empty;
        private int _pendingInterval = 0;
        private bool _isAnimationBlocked = false;
        private const int DrownDeathDurationMs = 3000;
        private float _targetSleepEffect = 0f;
        private float _currentSleepEffect = 0f;
        private bool _sleepTimecycleActive = false;
        private const string SleepTimecycleModifier = "hud_def_blur";
        private const float SleepEffectEpsilon = 0.01f;
        private const float SleepLerpSpeed = 0.05f;
        private float _targetSpeedRate = 1f;
        private float _currentSpeedRate = 1f;
        private bool _overloaded = false;
        private float _climbAnimRate = 1f;
        private bool _wasClimbing = false;
        private const float MobilityLerpSpeed = 0.1f;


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
            EventHandlers[Events.UPDATE_SLEEP_EFFECT] +=
                new Action<float>(OnSleepEffectUpdated);
            EventHandlers[Events.UPDATE_MOBILITY] +=
                new Action<float, bool>(OnMobilityUpdated);
            EventHandlers[Events.UPDATE_CLIMB_RATE] +=
                new Action<float>(OnClimbRateUpdated);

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

            RegisterCommand("sleep", new Action<string, List<object>, string>((source, args, raw) =>
            {
                if (args.Count < 1)
                    return;

                int value = Convert.ToInt32(args[0]);
                
                TriggerServerEvent(Events.SET_SLEEP, value);
            }), false);

            RegisterCommand("setweight", new Action<string, List<object>, string>((source, args, raw) =>
            {
                if (args.Count < 1)
                    return;

                if (float.TryParse(
                        args[0].ToString(),
                        System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out float value))
                {
                    TriggerServerEvent(Events.SET_WEIGHT, value);
                }
            }), false);

            RegisterCommand("setstat", new Action<string, List<object>, string>((source, args, raw) =>
            {
                if (args.Count < 2)
                    return;

                string name = args[0].ToString();

                if (float.TryParse(
                        args[1].ToString(),
                        System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out float statValue))
                {
                    TriggerServerEvent(Events.SET_STAT, name, statValue);
                }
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

        private void OnMobilityUpdated(float speedRate, bool overloaded)
        {
            _targetSpeedRate = Math.Max(0f, speedRate);
            _overloaded = overloaded;
        }

        private void OnClimbRateUpdated(float animRate)
        {
            _climbAnimRate = animRate;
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

            _currentAnimationKey = key;
            _pendingDictionary = dictionary;
            _pendingAnimation = animation;
            _pendingEnterAnimation = enterAnimation;
            _pendingExitAnimation = exitAnimation;
            _pendingPlaybackType = playbackType;
            _pendingInterval = interval;

            ApplyPendingAnimation();
        }

        private async void ApplyPendingAnimation()
        {
            int generation = ++_animationGeneration;
            int ped = PlayerPedId();

            ClearPedSecondaryTask(ped);

            if (string.IsNullOrEmpty(_pendingDictionary))
            {
                _isAnimationBlocked = false;
                return;
            }

            if (!IsSafeToPlayAnimation(ped))
            {
                _isAnimationBlocked = true;
                return;
            }

            _isAnimationBlocked = false;

            RequestAnimDict(_pendingDictionary);

            int attempts = 0;

            while (!HasAnimDictLoaded(_pendingDictionary) && attempts < 100)
            {
                await Delay(10);
                attempts++;
            }

            if (generation != _animationGeneration)
                return;

            if (!HasAnimDictLoaded(_pendingDictionary))
            {
                Debug.WriteLine($"[Metabolism] Animation dictionary not loaded: {_pendingDictionary}");
                return;
            }

            ped = PlayerPedId();
            string animationName = !string.IsNullOrEmpty(_pendingAnimation)
                ? _pendingAnimation
                : _pendingEnterAnimation;

            if (_pendingPlaybackType == "PERMANENT")
            {
                TaskPlayAnim(
                    ped, _pendingDictionary, animationName,
                    8f, -8f, -1, 1, 0f,
                    false, false, false
                );
            }
            else if (_pendingPlaybackType == "PERIODIC")
            {
                _ = RunPeriodicAnimation(
                    generation,
                    _pendingDictionary,
                    _pendingAnimation,
                    _pendingEnterAnimation,
                    _pendingExitAnimation,
                    _pendingInterval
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
                if (!IsSafeToPlayAnimation(ped))
                {
                    _isAnimationBlocked = true;
                    await Delay(500);
                    continue;
                }

                _isAnimationBlocked = false;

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

        private async void OnPlayerDied()
        {
            int ped = Game.PlayerPed.Handle;

            ResetAnimationState();
            ResetSleepEffect();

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

        private async Task PlayDrowningDeath(int ped)
        {
            SetEntityHealth(ped, GetEntityMaxHealth(ped));

            SetPedCanRagdoll(ped, true);
            SetPedToRagdoll(ped, DrownDeathDurationMs, DrownDeathDurationMs, 0, true, true, false);

            await Delay(DrownDeathDurationMs);

            SetEntityHealth(ped, 0);
        }

        private void ResetAnimationState()
        {
            _animationGeneration++;
            _currentAnimationKey = string.Empty;
            _pendingDictionary = string.Empty;
            _pendingAnimation = string.Empty;
            _pendingEnterAnimation = string.Empty;
            _pendingExitAnimation = string.Empty;
            _pendingPlaybackType = string.Empty;
            _pendingInterval = 0;
            _isAnimationBlocked = false;
            _currentClipset = null;
        }

        private bool IsSafeToPlayAnimation(int ped)
        {
            return !IsPedInAnyVehicle(ped, false)
                && !IsPedFalling(ped)
                && !IsPedRagdoll(ped)
                && !IsPedClimbing(ped)
                && !IsPedSwimming(ped)
                && !IsEntityDead(ped);
        }

        private async void OnPlayerSpawned(IDictionary<string, object> infos)
        {
            int ped = Game.PlayerPed.Handle;
            ResetAnimationState();
            ResetSleepEffect();
            ClearPedTasksImmediately(ped);
            ResetPedMovementClipset(ped, 0f);

            await Delay(500);

            EnablePvP();

            SetEntityMaxHealth(ped, 10000);
            SetEntityHealth(ped, 10000);
            SetPedSuffersCriticalHits(ped, true);

            // disable native drowning death
            SetPedDiesInWater(ped, false);
            SetPedDiesInSinkingVehicle(ped, false);
            SetPedMaxTimeUnderwater(ped, 999999f);
            SetPedMaxTimeInWater(ped, 999999f);

            TriggerServerEvent(Events.PLAYER_RESPAWNED);
        }

        private void OnSleepEffectUpdated(float intensity)
        {
            _targetSleepEffect = Math.Max(0f, Math.Min(1f, intensity));
            SendSleepEffectToNui(_targetSleepEffect);
        }

        private void ResetSleepEffect()
        {
            _targetSleepEffect = 0f;
            _currentSleepEffect = 0f;

            if (_sleepTimecycleActive)
            {
                ClearTimecycleModifier();
                _sleepTimecycleActive = false;
            }

            SendSleepEffectToNui(0f);
        }

        private void ResetMobility()
        {
            _targetSpeedRate = 1f;
            _currentSpeedRate = 1f;
            _overloaded = false;
            _climbAnimRate = 1f;
            _wasClimbing = false;
        }

        private void SendSleepEffectToNui(float value)
        {
            string formatted = value.ToString(System.Globalization.CultureInfo.InvariantCulture);
            SendNuiMessage("{\"action\":\"updateSleepEffect\", \"value\":" + formatted + "}");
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
        public Task OnMobilityTick()
        {
            int ped = PlayerPedId();

            // smooth the 1 Hz speed updates to avoid steppy changes
            _currentSpeedRate += (_targetSpeedRate - _currentSpeedRate) * MobilityLerpSpeed;

            bool climbing = IsPedClimbing(ped);

            if (climbing && !_wasClimbing)
            {
                // agility is resolved on demand, server-side
                TriggerServerEvent(Events.PLAYER_CLIMB_STARTED);
            }

            _wasClimbing = climbing;

            float rate = _currentSpeedRate;

            // the _SLOW_MOVEMENT restriction still wins, as a hard cap
            if (_restrictions.HasFlag(ActionRestriction.SLOW_MOVEMENT))
                rate = Math.Min(rate, 0.75f);

            // prototype : scale climbing by the agility-based animation rate
            if (climbing)
                rate = _climbAnimRate;

            SetPedMoveRateOverride(ped, rate);

            if (_overloaded)
            {
                // physically can't sprint or jump while overloaded
                DisableControlAction(0, 21, true);
                DisableControlAction(0, 22, true);
            }
            else if (IsControlJustPressed(0, 22) && !IsPedInAnyVehicle(ped, false))
            {
                // a jump just started -> let the server spend the stamina
                TriggerServerEvent(Events.PLAYER_JUMPED);
            }

            return Task.FromResult(0);
        }

        [Tick]
        public async Task OnSleepEffectTick()
        {
            await Delay(0);

            _currentSleepEffect += (_targetSleepEffect - _currentSleepEffect) * SleepLerpSpeed;

            bool shouldBeOff = _targetSleepEffect <= 0f
                && _currentSleepEffect < SleepEffectEpsilon;

            if (shouldBeOff)
            {
                _currentSleepEffect = 0f;

                if (_sleepTimecycleActive)
                {
                    ClearTimecycleModifier();
                    _sleepTimecycleActive = false;
                }

                return;
            }

            if (!_sleepTimecycleActive)
            {
                SetTimecycleModifier(SleepTimecycleModifier);
                _sleepTimecycleActive = true;
            }

            SetTimecycleModifierStrength(_currentSleepEffect);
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

            if (_isAnimationBlocked
                && _pendingPlaybackType == "PERMANENT"
                && IsSafeToPlayAnimation(ped))
            {
                ApplyPendingAnimation();
            }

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
