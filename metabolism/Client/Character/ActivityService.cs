using CitizenFX.Core;
using metabolism.Shared;
using System.Threading.Tasks;
using static CitizenFX.Core.Native.API;

namespace metabolism.Client.Character
{
    // Tells the server what the player is doing (underwater, sprinting): it drives the gauges
    public class ActivityService
    {
        private PlayerActivity _lastActivity = PlayerActivity.None;


        public async Task OnTick()
        {
            await BaseScript.Delay(100);

            // disable stamina consumption (the Stamina gauge is handled by the server)
            RestorePlayerStamina(Game.Player.Handle, 1.0f);

            int ped = PlayerPedId();
            PlayerActivity current = PlayerActivity.None;

            if (IsPedSwimmingUnderWater(ped))
            {
                current |= PlayerActivity.Underwater;
            }

            if (IsPedSprinting(ped))
            {
                current |= PlayerActivity.Sprinting;
            }

            // sent only when it changes
            if (current != _lastActivity)
            {
                _lastActivity = current;
                BaseScript.TriggerServerEvent(Events.PLAYER_ACTIVITY_CHANGED, (int)current);
            }
        }
    }
}