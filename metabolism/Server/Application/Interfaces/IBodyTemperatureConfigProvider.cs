using metabolism.Server.Domain;

namespace metabolism.Server.Application.Interfaces
{
    public interface IBodyTemperatureConfigProvider
    {
        BodyTemperatureSettings LoadBodyTemperatureSettings();
    }
}
