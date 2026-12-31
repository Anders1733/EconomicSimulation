using EconomicSimulation.Domain;

namespace EconomicSimulation.Infrastructure.Persistence;

public interface IWorldRepository
{
    void Save(World world);
    World? Load();
}