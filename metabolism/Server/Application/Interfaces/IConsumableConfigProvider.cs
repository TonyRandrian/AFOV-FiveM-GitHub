using metabolism.Server.Domain;
using System.Collections.Generic;

namespace metabolism.Server.Application.Interfaces
{
    public interface IConsumableConfigProvider
    {
        IReadOnlyList<ConsumableDefinition> LoadConsumables();
    }
}
