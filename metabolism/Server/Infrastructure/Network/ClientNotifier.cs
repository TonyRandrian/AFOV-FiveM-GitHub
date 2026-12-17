using CitizenFX.Core;
using metabolism.Server.Application.Interfaces;
using metabolism.Server.Application.Utils;
using metabolism.Server.Domain;
using metabolism.Shared;
using metabolism.Shared.DTOs;
using Newtonsoft.Json;
using System.Collections.Generic;

namespace metabolism.Server.Infrastructure.Network
{
    public class ClientNotifier : IClientNotifier
    {
        public void SendGauges(PlayerState state)
        {
            List<GaugeStateDto> permanents = new List<GaugeStateDto>();
            List<GaugeStateDto> hiddens = new List<GaugeStateDto>();

            foreach (CharacterGaugeStatus gauge in state.Gauges)
            {
                if (gauge.Definition.Name != "PV")
                {
                    if (gauge.Definition.DisplayType == GaugeDisplayTypeEnum.PERMANENT)
                    {
                        permanents.Add(new GaugeStateDto
                        {
                            Name = gauge.Definition.Name,
                            Value = gauge.Value,
                            Max = gauge.Max
                        });
                    }
                    else
                    {
                        hiddens.Add(new GaugeStateDto
                        {
                            Name = gauge.Definition.Name,
                            Value = gauge.Value,
                            Max = gauge.Max
                        });
                    }
                }
            }

            object response = new
            {
                Permanents = permanents,
                Hiddens = hiddens
            };

            string responseJson = JsonConvert.SerializeObject(response);
            state.Player.TriggerEvent(Events.UPDATE_STATE, responseJson);
        }

        public void SendBodyParts(PlayerState state)
        {
            List<object> responseList = new List<object>();

            foreach (BodyPartCharacterStatus bodyPart in state.BodyPartsStatus)
            {
                responseList.Add(new
                {
                    BodyPart = bodyPart,
                    BodyPartName = bodyPart.BodyPart.BodyPart.ToString()
                });
            }

            object response = new
            {
                BodyParts = responseList,
                state.Health
            };

            string responseJson = JsonConvert.SerializeObject(response);
            state.Player.TriggerEvent(Events.UPDATE_BODY_PART, responseJson);
        }

        public void SendPlayerDeath(PlayerState state)
        {
            state.Player.TriggerEvent(Events.PLAYER_DIED);
        }

        public void SendRestrictions(PlayerState state, ActionRestriction restrictions)
        {
            state.Player.TriggerEvent(Events.UPDATE_RESTRICTIONS, (int)restrictions);
        }

        public void SendMovementClipset(PlayerState state, string clipset)
        {
            state.Player.TriggerEvent(Events.UPDATE_MOVEMENT_CLIPSET, clipset ?? string.Empty);
        }

        public void SendAnimation(PlayerState state, AnimationRule animation)
        {
            state.Player.TriggerEvent(
                Events.UPDATE_ANIMATION,
                animation?.Dictionary ?? string.Empty,
                animation?.Animation ?? string.Empty,
                animation?.EnterAnimation ?? string.Empty,
                animation?.ExitAnimation ?? string.Empty,
                animation?.PlaybackType.ToString() ?? string.Empty,
                animation?.Interval ?? 0
            );
        }

        public void SendConsumables(PlayerState state, IReadOnlyList<ConsumableStateDto> items)
        {
            string json = JsonConvert.SerializeObject(items);
            state.Player.TriggerEvent(Events.UPDATE_CONSUMABLES, json);
        }

        public void SendSleepEffect(PlayerState state, float intensity)
        {
            state.Player.TriggerEvent(Events.UPDATE_SLEEP_EFFECT, intensity);
        }

        public void SendMovementSpeed(PlayerState state, float multiplier)
        {
            state.Player.TriggerEvent(Events.UPDATE_MOVEMENT_SPEED, multiplier);
        }

        public void SendFlyEffect(PlayerState state, float intensity)
        {
            state.Player.TriggerEvent(Events.UPDATE_FLY_EFFECT, intensity);
        }

        public void BroadcastNeedsAccident(PlayerState state)
        {
            BaseScript.TriggerClientEvent(Events.NEEDS_ACCIDENT, state.Handle);
        }

        public void SendTemperatureEffect(PlayerState state, float shiver, float blur)
        {
            state.Player.TriggerEvent(Events.UPDATE_TEMPERATURE_EFFECT, shiver, blur);
        }
    }
}
