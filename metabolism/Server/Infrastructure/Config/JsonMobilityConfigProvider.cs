using CitizenFX.Core;
using metabolism.Server.Application.Interfaces;
using metabolism.Server.Domain;
using Newtonsoft.Json;
using System;
using static CitizenFX.Core.Native.API;

namespace metabolism.Server.Infrastructure.Config
{
    public class JsonMobilityConfigProvider : IMobilityConfigProvider
    {
        private readonly string _resourceName;
        private readonly string _filePath;


        public JsonMobilityConfigProvider(string resourceName, string filePath = "mobility.json")
        {
            _resourceName = resourceName;
            _filePath = filePath;
        }

        public MobilityTuning LoadTuning()
        {
            string json = LoadResourceFile(_resourceName, _filePath);

            if (string.IsNullOrWhiteSpace(json))
                throw new InvalidOperationException($"[Metabolism] unable to load {_filePath}");

            MobilityTuning tuning = JsonConvert.DeserializeObject<MobilityTuning>(json)
                ?? throw new InvalidOperationException($"[Metabolism] mobility tuning loaded");

            Debug.WriteLine("[Metabolism] mobility tuning loaded");
            return tuning;
        }
    }
}
