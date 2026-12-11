using CitizenFX.Core;
using System.Threading.Tasks;
using static CitizenFX.Core.Native.API;

namespace metabolism.Client.Animations
{
    public static class AnimationPlayer
    {

        public static void SplitClip(string value, string defaultDictionary, out string dictionary, out string clip)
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

        public static async Task<bool> LoadAnimDict(string dictionary)
        {
            RequestAnimDict(dictionary);

            int attempts = 0;
            while (!HasAnimDictLoaded(dictionary) && attempts < 100)
            {
                await BaseScript.Delay(10);
                attempts++;
            }

            if (!HasAnimDictLoaded(dictionary))
            {
                Debug.WriteLine($"[Metabolism] Animation dictionary not loaded: {dictionary}");
                return false;
            }

            return true;
        }

        public static async Task PlayClipLooped(int ped, string dictionary, string clip, int durationMs)
        {
            TaskPlayAnim(ped, dictionary, clip, 8f, -8f, durationMs, 1, 0f, false, false, false);
            await BaseScript.Delay(durationMs);
        }

        public static async Task PlayClipAndHold(int ped, string dictionary, string clip)
        {
            TaskPlayAnim(ped, dictionary, clip, 8f, -8f, -1, 2, 0f, false, false, false); // 2 : hold last frame

            int durationMs = (int)(GetAnimDuration(dictionary, clip) * 1000f);
            await BaseScript.Delay(durationMs > 0 ? durationMs : 3000);
        }

        public static async Task PlayClipAndWait(int ped, string dictionary, string clip)
        {
            TaskPlayAnim(ped, dictionary, clip, 8f, -8f, -1, 0, 0f, false, false, false);

            await BaseScript.Delay(100);

            int waited = 100;
            while (IsEntityPlayingAnim(ped, dictionary, clip, 3) && waited < 10000)
            {
                await BaseScript.Delay(100);
                waited += 100;
            }
        }
    }
}
