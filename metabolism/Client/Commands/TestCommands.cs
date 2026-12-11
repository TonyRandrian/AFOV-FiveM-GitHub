using CitizenFX.Core;
using System;
using System.Collections.Generic;
using static CitizenFX.Core.Native.API;

namespace metabolism.Client.Commands
{
    // Test commands: /giveconsumable <id> [quantity], /sleep <value>, /setgauge <name> <value>
    public static class TestCommands
    {
        public static void Register()
        {
            RegisterCommand("giveconsumable", new Action<string, List<object>, string>((source, args, raw) =>
            {
                if (args.Count < 1)
                    return;

                string consumableId = args[0].ToString();
                int quantity = args.Count > 1 ? Convert.ToInt32(args[1]) : 1;

                BaseScript.TriggerServerEvent(Events.GIVE_CONSUMABLE, consumableId, quantity);
            }), false);

            RegisterCommand("sleep", new Action<string, List<object>, string>((source, args, raw) =>
            {
                if (args.Count < 1)
                    return;

                int value = Convert.ToInt32(args[0]);

                BaseScript.TriggerServerEvent(Events.SET_SLEEP, value);
            }), false);

            RegisterCommand("setgauge", new Action<string, List<object>, string>((source, args, raw) =>
            {
                if (args.Count < 2)
                    return;

                string name = args[0].ToString();

                if (float.TryParse(
                        args[1].ToString(),
                        System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture,
                        out float gaugeValue))
                {
                    BaseScript.TriggerServerEvent(Events.SET_GAUGE, name, gaugeValue);
                }
            }), false);
        }
    }
}