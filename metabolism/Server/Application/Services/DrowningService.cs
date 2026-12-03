using metabolism.Server.Application.Utils;
using metabolism.Server.Domain;
using System.Linq;

namespace metabolism.Server.Application.Services
{
    public class DrowningService
    {
        private const float DamagePerSecond = 2.5f;
        private const int NoBone = 0;
        private readonly PlayerRegistry _registry;
        private readonly BodyPartService _bodyParts;


        public DrowningService(PlayerRegistry registry, BodyPartService bodyParts)
        {
            _registry = registry;
            _bodyParts = bodyParts;
        }

        public void Update(float deltaSeconds)
        {
            foreach (PlayerState state in _registry.Snapshot())
            {
                CharacterGaugeStatus apnea = state.Gauges
                    .FirstOrDefault(g => g.Definition.Name == "Apnea");

                if (apnea == null || apnea.Value > 0f)
                    continue;

                _bodyParts.ApplyDamage(
                    state.Handle,
                    NoBone,
                    DamagePerSecond * deltaSeconds,
                    DamageSource.DROWNING);
            }
        }
    }
}
