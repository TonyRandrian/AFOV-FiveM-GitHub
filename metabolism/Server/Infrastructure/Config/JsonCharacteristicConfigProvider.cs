using CitizenFX.Core;
using metabolism.Server.Application.Interfaces;
using metabolism.Server.Domain;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using static CitizenFX.Core.Native.API;

namespace metabolism.Server.Infrastructure.Config
{
    public class JsonCharacteristicConfigProvider : ICharacteristicsConfigProvider
    {
        private readonly string _resourceName;
        private readonly string _filePath;


        public JsonCharacteristicConfigProvider(string resourceName, string filePath = "characteristics.json")
        {
            _resourceName = resourceName;
            _filePath = filePath;
        }

        public IReadOnlyList<CharacteristicDefinition> LoadCharacteristics()
        {
            string json = LoadResourceFile(_resourceName, _filePath);

            if (string.IsNullOrWhiteSpace(json))
                throw new InvalidOperationException($"[Metabolism] unable to load {_filePath}");

            List<CharacteristicDefinition> characteristics =
                JsonConvert.DeserializeObject<List<CharacteristicDefinition>>(json)
                ?? throw new InvalidOperationException($"[Metabolism] {_filePath} content not valid");

            Debug.WriteLine($"[Metabolism] {characteristics.Count} characteristics loaded");
            return characteristics;
        }
    }
}
