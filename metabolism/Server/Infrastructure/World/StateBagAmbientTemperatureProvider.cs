using CitizenFX.Core;
using metabolism.Server.Application.Interfaces;
using System;
using System.Globalization;

namespace metabolism.Server.Infrastructure.World
{
    public class StateBagAmbientTemperatureProvider : IAmbientTemperatureProvider
    {
        private const string AmbientTemperatureKey = "weather:ambientTemperature";
        private readonly StateBag _globalState;


        public StateBagAmbientTemperatureProvider(StateBag globalState)
        {
            _globalState = globalState;
        }

        public float? GetCelsius()
        {
            object raw = _globalState.Get(AmbientTemperatureKey);

            if (!(raw is IConvertible))
                return null;

            return Convert.ToSingle(raw, CultureInfo.InvariantCulture);
        }
    }
}
