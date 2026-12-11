using static CitizenFX.Core.Native.API;

namespace metabolism.Client.Hud
{
    // Messages to the React UI: { "action": ..., "value": ... }
    public static class Nui
    {
        // rawJsonValue is inserted as is: it must already be valid JSON (object, array, number...)
        public static void Send(string action, string rawJsonValue)
        {
            SendNuiMessage("{\"action\":\"" + action + "\",\"value\":" + rawJsonValue + "}");
        }

        public static void Send(string action, bool value)
        {
            Send(action, value ? "true" : "false");
        }

        public static void Send(string action, float value)
        {
            Send(action, value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}