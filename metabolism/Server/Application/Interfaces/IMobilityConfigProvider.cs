using metabolism.Server.Domain;

namespace metabolism.Server.Application.Interfaces
{
    public interface IMobilityConfigProvider
    {
        MobilityTuning LoadTuning();
    }
}
