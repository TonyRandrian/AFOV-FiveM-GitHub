using System;

namespace metabolism.Server.Domain
{
    public static class BodyTemperatureResolver
    {

        public static float ResolveTarget(float ambientCelsius, BodyTemperatureSettings settings)
        {
            if (ambientCelsius < settings.ComfortMinCelsius)
                return settings.NormalCelsius -
                    (settings.ComfortMinCelsius - ambientCelsius) * settings.ColdSensitivity;

            if (ambientCelsius > settings.ComfortMaxCelsius)
                return settings.NormalCelsius +
                    (ambientCelsius - settings.ComfortMaxCelsius) * settings.HeatSensitivity;

            return settings.NormalCelsius;
        }

        public static float Approach(float current, float target, float deltaSeconds, float responseSeconds)
        {
            float ratio = 1f - (float)Math.Exp(-deltaSeconds / responseSeconds);

            return current + (target - current) * ratio;
        }
    }
}