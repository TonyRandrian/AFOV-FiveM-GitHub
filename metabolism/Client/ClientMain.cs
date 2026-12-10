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
        private float _movementSpeedMultiplier = 1f;
        private const float ClimbBlockThreshold = 0.5f;
        private float _flyIntensity = 0f;
        private int _flyPed = 0;
        private const string FlyAsset = "core";
        private const string FlyEffect = "ent_amb_fly_swarm";
        // networked = other players see the flies too (set to false to test locally only)
        private static readonly bool NetworkedFlies = true;
        // one swarm per stage: intensity above which it appears, and its offset on the ped (side, front, height)
        private static readonly float[] FlyStageThresholds = { 0f, 0f, 0.2f, 0.35f, 0.5f, 0.65f, 0.8f, 0.9f };
        private static readonly float[,] FlyOffsets =
        {
            { 0f, 0f, 0.7f }, 
            { 0.2f, 0.1f, 0.5f },
            { -0.2f, 0.1f, 0.5f },
            { 0f, -0.2f, 0.4f },
            { 0.25f, -0.1f, 0.2f },
            { -0.25f, -0.1f, 0.2f },
            { 0f, 0.2f, 0.2f },  
            { 0f, 0f, 0.9f }
        };
        private readonly int[] _flyHandles = new int[FlyStageThresholds.Length];
        private const float FlyBaseScale = 0.8f;
        private const float FlyExtraScale = 0.5f;
        // needs accident: every client shows it on the concerned player (wet trousers + puddle)
        private const float AccidentWetHeight = 1.0f;        // wetness height on the ped, from the feet
        private const int AccidentWetDurationMs = 120000;    // trousers stay wet 2 min, then dry naturally
        private const float AccidentPuddleLifetime = 120f;
        // growing puddle: starts at this fraction of its final size, then spreads until the end of the animation
        private const float AccidentPuddleStartScale = 0.2f;
        private const int AccidentPuddleGrowStepMs = 400;
        private const int AccidentPuddleGrowFallbackMs = 4000; // used if the animation duration can't be read
        private const int AccidentPuddleDecal = 9000;
        private const float AccidentPuddleWidth = 1.0f;
        private const float AccidentPuddleLength = 0.8f;
        private readonly Dictionary<int, int> _wetPlayers = new Dictionary<int, int>(); // server id -> wet until (game timer)                                                            // accident animation (played by the concerned player only, synced to others by the game)
        private bool _isAccidentPlaying = false;
        private const string AccidentAnimDict = "anim@scripted@ulp_missions@injured_agent@";
        private static readonly AccidentAnimStep[] AccidentAnimSteps =
        {
            new AccidentAnimStep("enter"),
            new AccidentAnimStep("idle", 3000),
            new AccidentAnimStep("exit")
        };

        private class AccidentAnimStep
        {
            public string Clip { get; }
            public int LoopMs { get; } // 0 = play the clip once until its end, > 0 = loop it for that long

            public AccidentAnimStep(string clip, int loopMs = 0)
            {
                Clip = clip;
                LoopMs = loopMs;
            }
        }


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
            EventHandlers[Events.UPDATE_MOVEMENT_SPEED] +=
                new Action<float>(OnMovementSpeedUpdated);
            EventHandlers[Events.UPDATE_FLY_EFFECT] +=
                new Action<float>(OnFlyEffectUpdated);
            EventHandlers[Events.NEEDS_ACCIDENT] +=
                new Action<string>(OnNeedsAccident);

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
           
            RegisterCommand("setgauge", new Action<string, List<object>, string>((source, args, raw) =>
            {
                if (args.Count < 2)
                    return;

                string name = args[0].ToString();

                if (float.TryParse(
                        args[1].ToString(),
                        System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out float gaugeValue))
                {
                    TriggerServerEvent(Events.SET_GAUGE, name, gaugeValue);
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

        private void OnMovementSpeedUpdated(float multiplier)
        {
            _movementSpeedMultiplier = Math.Max(0f, Math.Min(1f, multiplier));
        }

        private void ApplyClimbBlock(int ped, float moveRate)
        {
            bool tooWeak = moveRate < ClimbBlockThreshold;

            // reset flags only last one frame: they must be set every frame
            if (tooWeak)
            {
                SetPedResetFlag(ped, 47, true);  // DisablePlayerVaulting (climb / vault)
                SetPedResetFlag(ped, 102, true); // DisablePlayerAutoVaulting
            }

            // config flag persists on the ped: set it both ways
            SetPedConfigFlag(ped, 146, tooWeak); // DisableLadderClimbing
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
                // optional transition played once before the loop (e.g. collapsing to the ground)
                bool hasTransition = !string.IsNullOrEmpty(_pendingAnimation)
                    && !string.IsNullOrEmpty(_pendingEnterAnimation);

                if (hasTransition)
                {
                    SplitClip(_pendingEnterAnimation, _pendingDictionary, out string enterDictionary, out string enterClip);

                    if (await LoadAnimDict(enterDictionary))
                    {
                        await PlayClipAndHold(ped, enterDictionary, enterClip);

                        // another animation was requested during the transition
                        if (generation != _animationGeneration)
                            return;
                    }
                }

                TaskPlayAnim(
                    ped, _pendingDictionary, animationName,
                    hasTransition ? 2f : 8f, -8f, -1, 1, 0f,   // slower blend after a transition: smoother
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
            ResetFlyEffect();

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
                && !IsEntityDead(ped)
                && !_isAccidentPlaying;
        }

        private async void OnPlayerSpawned(IDictionary<string, object> infos)
        {
            int ped = Game.PlayerPed.Handle;
            ResetAnimationState();
            ResetSleepEffect();
            ResetFlyEffect();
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

        private void OnFlyEffectUpdated(float intensity)
        {
            _flyIntensity = Math.Max(0f, Math.Min(1f, intensity));
        }

        private void OnNeedsAccident(string serverIdText)
        {
            if (!int.TryParse(serverIdText, out int serverId))
                return;

            // -1 : that player is not loaded around us: too far to see it anyway
            int player = GetPlayerFromServerId(serverId);
            if (player == -1)
                return;

            int ped = GetPlayerPed(player);
            if (!DoesEntityExist(ped))
                return;

            // yellowish puddle at his feet (decals are local: every client draws its own)
            _ = GrowPuddle(ped);

            // wet trousers, kept wet for a while by OnWetnessTick
            SetPedWetnessHeight(ped, AccidentWetHeight);
            _wetPlayers[serverId] = GetGameTimer() + AccidentWetDurationMs;

            // only the concerned player plays the animation: the game syncs it to the others
            if (serverId == GetPlayerServerId(PlayerId()))
                _ = PlayAccidentAnimation(ped);
        }

        private async Task PlayAccidentAnimation(int ped)
        {
            // in a vehicle, swimming, falling...: no animation (puddle and wet trousers still apply)
            if (_isAccidentPlaying || !IsSafeToPlayAnimation(ped))
                return;

            if (!await LoadAnimDict(AccidentAnimDict))
                return;
            
            _isAccidentPlaying = true;

            try
            {
                foreach (AccidentAnimStep step in AccidentAnimSteps)
                {
                    if (step.LoopMs > 0)
                        await PlayClipLooped(ped, AccidentAnimDict, step.Clip, step.LoopMs);
                    else if (step.Clip != "exit")
                        await PlayClipAndHold(ped, AccidentAnimDict, step.Clip);
                    else
                        await PlayClipAndWait(ped, AccidentAnimDict, step.Clip);
                }
            }
            finally
            {
                // hand control back to the gauge/injury animation system
                _isAccidentPlaying = false;
            }
        }

        // "dictionary/animation" -> both parts; a bare animation name uses the default dictionary
        private static void SplitClip(string value, string defaultDictionary, out string dictionary, out string clip)
        {
            int slash = value.IndexOf('/');

            if (slash > 0)
            {
                dictionary = value.Substring(0, slash);
                clip = value.Substring(slash + 1);
            }
            else
            {
                dictionary = defaultDictionary;
                clip = value;
            }
        }

        private async Task<bool> LoadAnimDict(string dictionary)
        {
            RequestAnimDict(dictionary);

            int attempts = 0;
            while (!HasAnimDictLoaded(dictionary) && attempts < 100)
            {
                await Delay(10);
                attempts++;
            }

            if (!HasAnimDictLoaded(dictionary))
            {
                Debug.WriteLine($"[Metabolism] Animation dictionary not loaded: {dictionary}");
                return false;
            }

            return true;
        }

        // loops a clip for a fixed time (for idle / loop animations)
        private async Task PlayClipLooped(int ped, string dictionary, string clip, int durationMs)
        {
            TaskPlayAnim(ped, dictionary, clip, 8f, -8f, durationMs, 1, 0f, false, false, false);
            await Delay(durationMs);
        }

        // plays a clip once and keeps its last frame instead of returning to the default (standing) pose,
        // so that the next animation blends from where this one ended
        private async Task PlayClipAndHold(int ped, string dictionary, string clip)
        {
            TaskPlayAnim(ped, dictionary, clip, 8f, -8f, -1, 2, 0f, false, false, false); // 2 = hold last frame

            // a held clip never stops "playing": wait for its duration instead
            int durationMs = (int)(GetAnimDuration(dictionary, clip) * 1000f);
            await Delay(durationMs > 0 ? durationMs : 3000);
        }

        // plays a clip once and waits for its end (10 s safety limit)
        private async Task PlayClipAndWait(int ped, string dictionary, string clip)
        {
            TaskPlayAnim(ped, dictionary, clip, 8f, -8f, -1, 0, 0f, false, false, false);

            // the clip may not be reported as playing on the very first frame
            await Delay(100);

            int waited = 100;
            while (IsEntityPlayingAnim(ped, dictionary, clip, 3) && waited < 10000)
            {
                await Delay(100);
                waited += 100;
            }
        }

        private void ResetFlyEffect()
        {
            _flyIntensity = 0f;
            StopFlies();
        }

        private void StopFlies()
        {
            for (int i = 0; i < _flyHandles.Length; i++)
            {
                if (_flyHandles[i] != 0 && DoesParticleFxLoopedExist(_flyHandles[i]))
                    StopParticleFxLooped(_flyHandles[i], false);

                _flyHandles[i] = 0;
            }
        }
         
        private async Task<bool> LoadFlyAsset()
        {
            if (HasNamedPtfxAssetLoaded(FlyAsset))
                return true;

            RequestNamedPtfxAsset(FlyAsset);

            int attempts = 0;
            while (!HasNamedPtfxAssetLoaded(FlyAsset) && attempts < 100)
            {
                await Delay(10);
                attempts++;
            }

            return HasNamedPtfxAssetLoaded(FlyAsset);
        }

        private int StartFlySwarm(int ped, int index, float scale)
        {
            float x = FlyOffsets[index, 0];
            float y = FlyOffsets[index, 1];
            float z = FlyOffsets[index, 2];

            UseParticleFxAsset(FlyAsset);

            if (NetworkedFlies)
                return StartNetworkedParticleFxLoopedOnEntity(FlyEffect, ped, x, y, z, 0f, 0f, 0f, scale, false, false, false);

            return StartParticleFxLoopedOnEntity(FlyEffect, ped, x, y, z, 0f, 0f, 0f, scale, false, false, false);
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

            // global movement speed: applied every frame (the native resets each frame)
            float moveRate = _movementSpeedMultiplier;

            if (_restrictions.HasFlag(ActionRestriction.SLOW_MOVEMENT))
                moveRate = Math.Min(moveRate, 0.75f);

            SetPedMoveRateOverride(ped, moveRate);
            ApplyClimbBlock(ped, moveRate);

            return Task.FromResult(0);
        }

        // Puddle centred under the ped, aligned with the direction he faces
        // (a fixed side vector would point every puddle north, whatever the ped's orientation).
        private void GetPuddlePlacement(int ped, out Vector3 position, out float forwardX, out float forwardY)
        {
            position = GetEntityCoords(ped, true);
            float groundZ = 0f;

            if (!GetGroundZFor_3dCoord(position.X, position.Y, position.Z, ref groundZ, false))
                groundZ = position.Z - 1f;

            position.Z = groundZ + 0.05f;

            // GTA forward vector from the heading (degrees)
            double heading = GetEntityHeading(ped) * Math.PI / 180.0;
            forwardX = (float)-Math.Sin(heading);
            forwardY = (float)Math.Cos(heading);
        }

        private int AddPuddleDecal(int decalType, Vector3 position, float forwardX, float forwardY, float width, float length)
        {
            return AddDecal(
                decalType,
                position.X, position.Y, position.Z,
                0f, 0f, -1f,               // projected straight down onto the ground
                forwardX, forwardY, 0f,    // decal orientation follows the ped
                width, length,
                1f, 0.85f, 0.2f, 1f,       // yellowish tint
                AccidentPuddleLifetime,
                false, false, false);
        }

        // full-size puddle at once (used by /puddletest)
        private int DrawPuddle(int ped, int decalType, float width, float length)
        {
            GetPuddlePlacement(ped, out Vector3 position, out float forwardX, out float forwardY);
            return AddPuddleDecal(decalType, position, forwardX, forwardY, width, length);
        }

        // A decal can't be resized once placed: the puddle "grows" by replacing it
        // with a slightly bigger one at each step, over the duration of the accident animation.
        private async Task GrowPuddle(int ped)
        {
            // place it where the ped stands when it starts, even if he moves a bit afterwards
            GetPuddlePlacement(ped, out Vector3 position, out float forwardX, out float forwardY);

            int durationMs = AccidentPuddleGrowFallbackMs;

            if (await LoadAnimDict(AccidentAnimDict))
            {
                // the puddle spreads over the whole sequence
                float seconds = 0f;
                foreach (AccidentAnimStep step in AccidentAnimSteps)
                {
                    seconds += step.LoopMs > 0
                        ? step.LoopMs / 1000f
                        : GetAnimDuration(AccidentAnimDict, step.Clip);
                }

                if (seconds > 0f)
                    durationMs = (int)(seconds * 1000f);
            }

            int steps = Math.Max(1, durationMs / AccidentPuddleGrowStepMs);
            int previous = 0;

            for (int i = 1; i <= steps; i++)
            {
                // fast at first, then slower: like a liquid spreading
                float t = (float)i / steps;
                float eased = 1f - (1f - t) * (1f - t);
                float scale = AccidentPuddleStartScale + (1f - AccidentPuddleStartScale) * eased;

                int decal = AddPuddleDecal(
                    AccidentPuddleDecal, position, forwardX, forwardY,
                    AccidentPuddleWidth * scale, AccidentPuddleLength * scale);

                // new one first, then remove the old one: no frame without a puddle
                if (previous != 0)
                    RemoveDecal(previous);

                previous = decal;

                if (i < steps)
                    await Delay(AccidentPuddleGrowStepMs);
            }
        }

        [Tick]
        public async Task OnWetnessTick()
        {
            await Delay(500);

            if (_wetPlayers.Count == 0)
                return;

            int now = GetGameTimer();

            foreach (int serverId in new List<int>(_wetPlayers.Keys))
            {
                if (now >= _wetPlayers[serverId])
                {
                    _wetPlayers.Remove(serverId);
                    continue;
                }

                int player = GetPlayerFromServerId(serverId);
                if (player == -1)
                    continue;

                int ped = GetPlayerPed(player);
                if (DoesEntityExist(ped))
                    SetPedWetnessHeight(ped, AccidentWetHeight);
            }
        }

        [Tick]
        public async Task OnFlyEffectTick()
        {
            await Delay(500);

            int ped = PlayerPedId();

            // new ped (respawn, model change): the swarms were attached to the old one
            if (ped != _flyPed)
            {
                StopFlies();
                _flyPed = ped;
            }

            if (_flyIntensity <= 0f || IsEntityDead(ped))
            {
                StopFlies();
                return;
            }

            if (!await LoadFlyAsset())
                return;

            // swarms get bigger as hygiene drops
            float scale = FlyBaseScale + FlyExtraScale * _flyIntensity;

            for (int i = 0; i < _flyHandles.Length; i++)
            {
                bool wanted = _flyIntensity > FlyStageThresholds[i];
                bool running = _flyHandles[i] != 0 && DoesParticleFxLoopedExist(_flyHandles[i]);

                if (wanted && !running)
                {
                    _flyHandles[i] = StartFlySwarm(ped, i, scale);
                }
                else if (!wanted && running)
                {
                    StopParticleFxLooped(_flyHandles[i], false);
                    _flyHandles[i] = 0;
                }
                else if (running)
                {
                    SetParticleFxLoopedScale(_flyHandles[i], scale);
                }
            }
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
