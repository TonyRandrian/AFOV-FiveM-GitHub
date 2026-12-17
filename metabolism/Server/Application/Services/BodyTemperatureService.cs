using metabolism.Server.Application.Interfaces;
using metabolism.Server.Application.Utils;
using metabolism.Server.Domain;
using System;
using System.Linq;

namespace metabolism.Server.Application.Services
{
    public class BodyTemperatureService
    {
        private const string TemperatureGaugeName = "Temperature";
        private readonly PlayerRegistry _registry;
        private readonly IAmbientTemperatureProvider _ambientTemperature;
        private readonly BodyTemperatureSettings _settings;


        public BodyTemperatureService(
            PlayerRegistry registry,
            IAmbientTemperatureProvider ambientTemperature,
            IBodyTemperatureConfigProvider configProvider)
        {
            _registry = registry;
            _ambientTemperature = ambientTemperature;
            _settings = configProvider.LoadBodyTemperatureSettings();
        }

        public void Update(float deltaSeconds)
        {
            float? ambient = _ambientTemperature.GetCelsius();

            /// weather resource not started: the body temperature does not move
            if (!ambient.HasValue)
                return;

            /// same weather for everybody: the target is computed once
            float target = BodyTemperatureResolver.ResolveTarget(ambient.Value, _settings);

            foreach (PlayerState state  in _registry.Snapshot())
            {
                if (state.Health.IsDead)
                    continue;

                CharacterGaugeStatus body = state.Gauges
                    .FirstOrDefault(g => g.Definition.Name == TemperatureGaugeName);

                if (body == null)
                    continue;

                float next = BodyTemperatureResolver.Approach(
                    body.Value, target, deltaSeconds,  _settings.ResponseSeconds);

                body.Value = Math.Max(body.Definition.DefaultMinValue, Math.Min(body.Max, next));
            }
        }
    }
}
