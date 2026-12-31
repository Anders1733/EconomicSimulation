using EconomicSimulation.Nucleus.State;

namespace EconomicSimulation.Nucleus.Engine;

public interface IWorldSystem
{
    void Run(World world);
}