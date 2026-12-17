using CitizenFX.Core;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using static CitizenFX.Core.Native.API;

namespace metabolism.Client.Effects
{
    public class ScreenBlurService
    {
        private const string BlurTimecycleModifier = "hud_def_blur";
        private const float BlurEpsilon = 0.01f;
        private const float BlurLerpSpeed = 0.05f;

        private readonly Dictionary<string, float> _intensities = new Dictionary<string, float>();
        private float _targetBlur = 0f;
        private float _currentBlur = 0f;
        private bool _isTimecycleActive = false;


        public void SetIntensity(string source, float intensity)
        {
            _intensities[source] = Math.Max(0f, Math.Min(1f, intensity));
            _targetBlur = 0f;

            foreach (float value in _intensities.Values)
                _targetBlur = Math.Max(_targetBlur, value);
        }

        public void Reset()
        {
            _intensities.Clear();
            _targetBlur = 0f;
            StopBlur();
        }

        /// every frame: the blur slowly follows the target intensity
        public async Task OnTick()
        {
            await BaseScript.Delay(0);

            _currentBlur += (_targetBlur - _currentBlur) * BlurLerpSpeed;

            if (_targetBlur <= 0f && _currentBlur < BlurEpsilon)
            {
                StopBlur();
                return;
            }

            if (!_isTimecycleActive)
            {
                SetTimecycleModifier(BlurTimecycleModifier);
                _isTimecycleActive = true;
            }

            SetTimecycleModifierStrength(_currentBlur);
        }

        private void StopBlur()
        {
            _currentBlur = 0f;

            if (_isTimecycleActive)
            {
                ClearTimecycleModifier();
                _isTimecycleActive = false;
            }
        }
    }
}
