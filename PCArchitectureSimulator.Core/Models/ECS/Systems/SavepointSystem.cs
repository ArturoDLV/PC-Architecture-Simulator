namespace ECSSystems;

using System.Collections.Generic;

internal sealed class SavepointSystem : ISystem
{
    private readonly SimulatorSystem SavedSimulation;
    private readonly Dictionary<ulong, SimulatorSystem> SavedTimestamps = new Dictionary<ulong, SimulatorSystem>();

    public SavepointSystem(SimulatorSystem SavedSimulation)
    {
        this.SavedSimulation = SavedSimulation;
    }

    public SimulatorSystem? GetSavedTimestamp(ulong Timestamp)
    {
        if (SavedTimestamps.TryGetValue(Timestamp, out SimulatorSystem? saved) == true)
        {
            SimulatorSystem restoredSimulation = new SimulatorSystem(saved);
            return restoredSimulation;
        }

        return null;
    }

    public bool TrySaveCurrentTimestamp()
    {
        ulong currentTimestamp = SavedSimulation.SimulationTime;
        if (SavedTimestamps.ContainsKey(currentTimestamp))
        {
            return false;
        }

        SavedTimestamps[currentTimestamp] = new SimulatorSystem(SavedSimulation);
        return true;
    }

    public bool TryDeleteTimestamp(ulong Timestamp)
    {
        return SavedTimestamps.Remove(Timestamp);
    }

    public List<ulong> GetSavedTimestamps()
    {
        return new List<ulong>(SavedTimestamps.Keys);
    }
}