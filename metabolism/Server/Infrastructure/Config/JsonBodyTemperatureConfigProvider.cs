using CitizenFX.Core;
using metabolism.Server.Application.Interfaces;
using metabolism.Server.Domain;
using Newtonsoft.Json;
using System;
using static CitizenFX.Core.Native.API;


namespace metabolism.Server.Infrastructure.Config
{
    public class JsonBodyTemperatureConfigProvider : IBodyTemperatureConfigProvider
    {
        private readonly string _resourceName;
        private readonly string _filePath;


        public JsonBodyTemperatureConfigProvider(string resourceName, string filePath = "body-temperature.json")
        {
            _resourceName = resourceName;
            _filePath = filePath;
        }

        public BodyTemperatureSettings LoadBodyTemperatureSettings()
        {
            string json = LoadResourceFile(_resourceName, _filePath);

            if (string.IsNullOrWhiteSpace(json))
                throw new InvalidOperationException($"[Metabolism] Unable to load {_filePath}");

            BodyTemperatureSettings settings =
                JsonConvert.DeserializeObject<BodyTemperatureSettings>(json)
                ?? throw new InvalidOperationException($"[Metabolism] {_filePath} content not valid");

            if (settings.ResponseSeconds <= 0f)
                throw new InvalidOperationException($"[Metabolism] {_filePath} : ResponseSeconds must be greater than 0");

            if (settings.ComfortMinCelsius > settings.ComfortMaxCelsius)
                throw new InvalidOperationException($"[Metabolism] {_filePath} : ComfortMinCelsius must not exceed ComfortMaxCelsius");

            if (settings.Effects == null)
                throw new InvalidOperationException($"[Metabolism] {_filePath} : Effects is missing");

            Debug.WriteLine($"[Metabolism] Body temperature settings loaded.");
            return settings;
        }
    }
}
