using metabolism.Server.Application.Interfaces;
using metabolism.Server.Domain;
using System.Collections.Generic;
using System;
using static CitizenFX.Core.Native.API;
using Newtonsoft.Json;
using CitizenFX.Core;

namespace metabolism.Server.Infrastructure.Config
{
    public class JsonConsumableConfigProvider : IConsumableConfigProvider
    {
        private readonly string _resourceName;
        private readonly string _filePath;


        public JsonConsumableConfigProvider(string resourceName, string filePath = "consumables.json")
        {
            _resourceName = resourceName;
            _filePath = filePath;
        }

        public IReadOnlyList<ConsumableDefinition> LoadConsumables()
        {
            string json = LoadResourceFile(_resourceName, _filePath);

            if (string.IsNullOrWhiteSpace(json))
                throw new InvalidOperationException($"[Metabolism] Unable to load {_filePath}");

            List<ConsumableDefinition> consumables =
                JsonConvert.DeserializeObject<List<ConsumableDefinition>>(json)
                ?? throw new InvalidOperationException($"[Metabolism] {_filePath} content not valid");

            Debug.WriteLine($"[Metabolism] {consumables.Count} consumables loaded");
            return consumables;
        }
    }
}
