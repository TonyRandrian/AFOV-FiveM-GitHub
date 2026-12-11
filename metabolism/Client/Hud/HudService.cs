using System.Threading.Tasks;
using static CitizenFX.Core.Native.API;

namespace metabolism.Client.Hud
{
    // HUD visibility and forwarding of the server state to the UI
    public class HudService
    {
        // K: shows / hides the detailed HUD (body + hidden gauges)
        private const int ToggleHudControl = 311;

        private bool _isHudVisible = false;
        private bool _isAllHudVisible = true;


        public void OnStateUpdated(string gaugesJson)
        {
            Nui.Send("updateState", gaugesJson);
        }

        public void OnBodyPartUpdated(string bodyPartJson)
        {
            Nui.Send("updateBodyParts", bodyPartJson);
        }

        // every frame: hides everything in menus / cutscenes, toggles the detailed HUD
        public Task OnTick()
        {
            bool shouldShow = !(IsPauseMenuActive()
                || IsWarningMessageActive()
                || IsCutsceneActive()
                || GetIsLoadingScreenActive());

            if (shouldShow != _isAllHudVisible)
            {
                SetAllHudVisible(shouldShow);
            }

            if (IsControlJustPressed(0, ToggleHudControl))
            {
                SetHudVisible(!_isHudVisible);
            }

            return Task.FromResult(0);
        }

        private void SetHudVisible(bool visible)
        {
            _isHudVisible = visible;
            Nui.Send("setHudVisible", visible);
            HealMenuService.PlayMenuSound("NAV_UP_DOWN");
        }

        private void SetAllHudVisible(bool visible)
        {
            _isAllHudVisible = visible;
            Nui.Send("setAllHudVisible", visible);
        }
    }
}