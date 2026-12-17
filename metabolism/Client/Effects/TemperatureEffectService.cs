using CitizenFX.Core;
using metabolism.Client.Animations;
using System;
using System.Threading.Tasks;
using static CitizenFX.Core.Native.API;

namespace metabolism.Client.Effects
{
    // Cold: trembling camera + shivering animation. Heat: blurred screen.
    public class TemperatureEffectService
    {
        private const string BlurSource = "heat";
        private const string ShiverShake = "ROAD_VIBRATION_SHAKE";
        private const float ShiverMaxAmplitude = 0.6f;
        private const string ShiverAnimDict = "amb@world_human_bum_standing@twitchy@idle_a";
        private const string ShiverAnimClip = "idle_a";
        private const int ShiverAnimFlags = 48; // 16 (upper body) + 32 (the player can still move)
        private const int ShiverAnimIntervalMs = 15000;

        private readonly AnimationGuard _guard;
        private readonly InjuryAnimationService _injuryAnimations;
        private readonly ScreenBlurService _screenBlur;

        private float _shiver = 0f;
        private bool _isShaking = false;
        private int _nextAnimationAt = 0;


        public TemperatureEffectService(
            AnimationGuard guard,
            InjuryAnimationService injuryAnimations,
            ScreenBlurService screenBlur)
        {
            _guard = guard;
            _injuryAnimations = injuryAnimations;
            _screenBlur = screenBlur;
        }

        public void OnTemperatureEffectUpdated(float shiver, float blur)
        {
            _shiver = Math.Max(0f, Math.Min(1f, shiver));
            _screenBlur.SetIntensity(BlurSource, blur);
        }

        public void Reset()
        {
            _shiver = 0f;
            _screenBlur.SetIntensity(BlurSource, 0f);
            StopShivering(PlayerPedId());
        }

        public async Task OnTick()
        {
            await BaseScript.Delay(200);

            int ped = PlayerPedId();

            if (_shiver <= 0f || IsEntityDead(ped))
            {
                StopShivering(ped);
                return;
            }

            UpdateShake();
            await UpdateAnimation(ped);
        }

        private void UpdateShake()
        {
            float amplitude = _shiver * ShiverMaxAmplitude;

            if (!_isShaking || !IsGameplayCamShaking())
            {
                ShakeGameplayCam(ShiverShake, amplitude);
                _isShaking = true;
            }

            SetGameplayCamShakeAmplitude(amplitude);
        }

        private async Task UpdateAnimation(int ped)
        {
            if (GetGameTimer() < _nextAnimationAt)
                return;

            // never over an injury animation, nor while the player is aiming
            if (!_guard.IsSafeToPlay(ped)
                || _injuryAnimations.HasActiveAnimation
                || IsPlayerFreeAiming(PlayerId()))
                return;

            _nextAnimationAt = GetGameTimer() + ShiverAnimIntervalMs;

            if (!await AnimationPlayer.LoadAnimDict(ShiverAnimDict))
                return;

            // the player may have warmed up or died while the dictionary was loading
            if (_shiver <= 0f || IsEntityDead(ped))
                return;

            TaskPlayAnim(ped, ShiverAnimDict, ShiverAnimClip, 2f, -2f, -1, ShiverAnimFlags, 0f, false, false, false);
        }

        private void StopShivering(int ped)
        {
            if (_isShaking)
            {
                StopGameplayCamShaking(true);
                _isShaking = false;
            }

            if (_nextAnimationAt != 0)
            {
                StopAnimTask(ped, ShiverAnimDict, ShiverAnimClip, 2f);
                _nextAnimationAt = 0;
            }
        }
    }
}