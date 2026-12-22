/// <summary>
/// Everything a creature behaviour needs during the daily tick, passed in one object
/// so behaviours never have to search the scene.
/// </summary>
public class SimContext
{
    public int Day;
    public int Tick;
    public EnvironmentState Environment;
    public AlgaeGrowth Algae;
    public PopulationTracker Tracker;
    public SpawnFactory Factory;
}
