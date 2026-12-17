using CitizenFX.Core;
using metabolism.Server.Application.Handlers;
using metabolism.Server.Application.Mappers;
using metabolism.Server.Application.Services;
using metabolism.Server.Application.Utils;
using metabolism.Server.Infrastructure.Config;
using metabolism.Server.Infrastructure.Network;
using metabolism.Server.Infrastructure.World;
using System;
using System.Threading.Tasks;
using static CitizenFX.Core.Native.API;

namespace metabolism.Server
{
    public class ServerMain : BaseScript
    {
        private readonly GaugeService _gauges;
        private readonly DrowningService _drowning;
        private readonly BodyTemperatureService _bodyTemperature;
        private readonly TemperatureEffectService _temperatureEffects;


        public ServerMain()
        {
            string resourceName = GetCurrentResourceName();

            JsonGaugeConfigProvider gaugeConfig = new JsonGaugeConfigProvider(resourceName);
            JsonBodyPartConfigProvider bodyPartConfig = new JsonBodyPartConfigProvider(resourceName);
            JsonRestrictionConfigProvider restrictionConfig = new JsonRestrictionConfigProvider(resourceName);
            JsonDamageSourceConfigProvider damageSourceConfig = new JsonDamageSourceConfigProvider(resourceName);
            JsonAnimationConfigProvider animationConfig = new JsonAnimationConfigProvider(resourceName);
            JsonConsumableConfigProvider consumableConfig = new JsonConsumableConfigProvider(resourceName);
            JsonGaugeRestrictionConfigProvider gaugeRestrictionConfig = new JsonGaugeRestrictionConfigProvider(resourceName);
            JsonBodyTemperatureConfigProvider bodyTemperatureConfig = new JsonBodyTemperatureConfigProvider(resourceName);

            PlayerRegistry registry = new PlayerRegistry();
            ClientNotifier notifier = new ClientNotifier();
            BoneBodyPartMapper boneMapper = new BoneBodyPartMapper();

            PlayerSessionService sessions = new PlayerSessionService(gaugeConfig, bodyPartConfig, registry, notifier);
            RestrictionService restrictions = new RestrictionService(notifier, restrictionConfig, gaugeRestrictionConfig);
            AnimationService animations = new AnimationService(notifier, animationConfig);
            SleepEffectService sleepEffect = new SleepEffectService(notifier);
            MovementSpeedService movementSpeed = new MovementSpeedService(notifier);
            FlyEffectService flyEffect = new FlyEffectService(notifier);
            NeedsAccidentService needsAccident = new NeedsAccidentService(notifier);
            _gauges = new GaugeService(registry,
                notifier,
                restrictions,
                animations,
                sleepEffect,
                movementSpeed,
                flyEffect,
                needsAccident);
            BodyPartService bodyParts = new BodyPartService(
                registry,
                notifier,
                boneMapper,
                damageSourceConfig,
                restrictions,
                animations);
            _drowning = new DrowningService(registry, bodyParts);
            _bodyTemperature = new BodyTemperatureService(
                registry,
                new StateBagAmbientTemperatureProvider(GlobalState),
                bodyTemperatureConfig);
            _temperatureEffects = new TemperatureEffectService(registry, notifier, bodyParts, bodyTemperatureConfig);
            ConsumableService consumables = new ConsumableService(registry, notifier, restrictions, animations, consumableConfig);

            PlayerEventsHandler handler = new PlayerEventsHandler(sessions, _gauges, bodyParts, consumables);

            EventHandlers[Events.PLAYER_JOINED] += new Action<Player>(handler.OnJoined);
            EventHandlers[Events.PLAYER_DROPPED] += new Action<Player>(handler.OnDropped);
            EventHandlers[Events.PLAYER_ACTIVITY_CHANGED] += new Action<Player, int>(handler.OnActivityChanged);
            EventHandlers[Events.PLAYER_DAMAGED] += new Action<Player, int, float, int>(handler.OnPlayerDamaged);
            EventHandlers[Events.PLAYER_RESPAWNED] += new Action<Player>(handler.OnPlayerRespawned);
            EventHandlers[Events.USE_CONSUMABLE] += new Action<Player, string, string>(handler.OnUseConsumable);
            EventHandlers[Events.GIVE_CONSUMABLE] += new Action<Player, string, int>(handler.OnGiveConsumable);
            EventHandlers[Events.SET_SLEEP] += new Action<Player, int>(handler.SetSleep);
            EventHandlers[Events.SET_GAUGE] += new Action<Player, string, float>(handler.SetGauge);

            Debug.WriteLine("[Metabolism] Script started");
        }

        [Tick]
        private async Task OnTick()
        {
            await Delay(1000);
            _bodyTemperature.Update(1f);
            _gauges.Update(1f);
            _drowning.Update(1f);
            _temperatureEffects.Update(1f);
        }
    }
}
