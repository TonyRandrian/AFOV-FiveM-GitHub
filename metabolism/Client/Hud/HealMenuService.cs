using CitizenFX.Core;
using System.Collections.Generic;
using static CitizenFX.Core.Native.API;

namespace metabolism.Client.Hud
{
    // Heal menu (/heal, G): inventory of consumables and choice of the body part to treat
    public class HealMenuService
    {
        private bool _isHealMenuOpen = false;


        public void Toggle()
        {
            Debug.WriteLine("Toggle Heal Menu activated");
            _isHealMenuOpen = !_isHealMenuOpen;
            SetNuiFocus(_isHealMenuOpen, _isHealMenuOpen);
            Nui.Send("toggleHealMenu", _isHealMenuOpen);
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
    }
}