using CitizenFX.Core;
using metabolism.Client.Hud;
using System;
using System.Threading.Tasks;
using static CitizenFX.Core.Native.API;

namespace metabolism.Client.Effects
{
    // Low sleep: blurred screen (timecycle) + eyes closing (UI overlay)
    public class SleepEffectService
    {
        private const string SleepTimecycleModifier = "hud_def_blur";
        private const float SleepEffectEpsilon = 0.01f;
        private const float SleepLerpSpeed = 0.05f;

        private float _targetSleepEffect = 0f;
        private float _currentSleepEffect = 0f;
        private bool _sleepTimecycleActive = false;


        public void OnSleepEffectUpdated(float intensity)
        {
            _targetSleepEffect = Math.Max(0f, Math.Min(1f, intensity));
            Nui.Send("updateSleepEffect", _targetSleepEffect);
        }

        public void Reset()
        {
            _targetSleepEffect = 0f;
            _currentSleepEffect = 0f;

            if (_sleepTimecycleActive)
            {
                ClearTimecycleModifier();
                _sleepTimecycleActive = false;
            }

            Nui.Send("updateSleepEffect", 0f);
        }

        // every frame: the blur slowly follows the target intensity
        public async Task OnTick()
        {
            await BaseScript.Delay(0);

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
    }
}