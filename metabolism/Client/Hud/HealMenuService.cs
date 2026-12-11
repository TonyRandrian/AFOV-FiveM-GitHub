using CitizenFX.Core;
using System.Collections.Generic;
using static CitizenFX.Core.Native.API;

namespace metabolism.Client.Hud
{
    // Heal menu (/heal, G): inventory of consumables and choice of the body part to treat
    public class HealMenuService
    {
        private const string MenuSoundSet = "HUD_FRONTEND_DEFAULT_SOUNDSET";
        // sounds the UI is allowed to play (see UI/src/utils/nui.js)
        private static readonly HashSet<string> AllowedSounds = new HashSet<string>
        {
            "NAV_UP_DOWN", "NAV_LEFT_RIGHT", "SELECT", "BACK", "ERROR"
        };

        private bool _isHealMenuOpen = false;


        public void Toggle()
        {
            _isHealMenuOpen = !_isHealMenuOpen;
            SetNuiFocus(_isHealMenuOpen, _isHealMenuOpen);
            Nui.Send("toggleHealMenu", _isHealMenuOpen);
            PlayMenuSound(_isHealMenuOpen ? "SELECT" : "BACK");
        }

        public void OnConsumablesUpdated(string consumablesJson)
        {
            Nui.Send("updateConsumables", consumablesJson);
        }

        // NUI callback "useConsumable"
        public void OnNuiUseConsumable(IDictionary<string, object> data, CallbackDelegate callback)
        {
            string consumableId = data["consumableId"].ToString();
            string targetZone = data["targetZone"].ToString();

            BaseScript.TriggerServerEvent(Events.USE_CONSUMABLE, consumableId, targetZone);

            callback(new { ok = true });
        }

        // NUI callback "closeHealMenu"
        public void OnNuiClose(IDictionary<string, object> data, CallbackDelegate callback)
        {
            _isHealMenuOpen = false;
            SetNuiFocus(false, false);
            callback(new { ok = true });
        }

        // NUI callback "playSound": native GTA menu sounds for the UI navigation
        public void OnNuiPlaySound(IDictionary<string, object> data, CallbackDelegate callback)
        {
            if (data.TryGetValue("name", out object name) && name != null)
                PlayMenuSound(name.ToString());

            callback(new { ok = true });
        }

        public static void PlayMenuSound(string name)
        {
            if (AllowedSounds.Contains(name))
                PlaySoundFrontend(-1, name, MenuSoundSet, true);
        }
    }
}