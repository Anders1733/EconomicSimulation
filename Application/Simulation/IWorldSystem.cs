using EconomicSimulation.Domain;

namespace EconomicSimulation.Application.Simulation;

public interface IWorldSystem
{
    void Run(World world);
}