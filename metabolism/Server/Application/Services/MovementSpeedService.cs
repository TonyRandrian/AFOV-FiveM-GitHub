using metabolism.Server.Application.Interfaces;
using metabolism.Server.Application.Utils;
using metabolism.Server.Domain;

namespace metabolism.Server.Application.Services
{
    public class MovementSpeedService
    {
        private readonly IClientNotifier _notifier;


        public MovementSpeedService(IClientNotifier notifier)
        {
            _notifier = notifier;
        }

        public void Refresh(PlayerState state)
        {
            float multiplier = MovementSpeedResolver.Resolve(state.Gauges)
                * state.TemperatureSpeedMultiplier;
            _notifier.SendMovementSpeed(state, multiplier);
        }
    }
}
