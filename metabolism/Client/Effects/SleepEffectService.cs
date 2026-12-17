using metabolism.Client.Hud;
using System;

namespace metabolism.Client.Effects
{
    // Low sleep: blurred screen + eyes closing (UI overlay)
    public class SleepEffectService
    {
        private const string BlurSource = "sleep";
        private readonly ScreenBlurService _screenBlur;


        public SleepEffectService(ScreenBlurService screenBlur)
        {
            _screenBlur = screenBlur;
        }

        public void OnSleepEffectUpdated(float intensity)
        {
            float clamped = Math.Max(0f, Math.Min(1f, intensity));

            _screenBlur.SetIntensity(BlurSource, clamped);
            Nui.Send("updateSleepEffect", clamped);
        }

        public void Reset()
        {
            _screenBlur.SetIntensity(BlurSource, 0f);
            Nui.Send("updateSleepEffect", 0f);
        }
    }
}