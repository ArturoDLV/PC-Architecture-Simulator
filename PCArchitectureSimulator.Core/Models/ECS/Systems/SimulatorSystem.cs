namespace ECSSystems;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;

using Helpers;
using ECSEntities;
using ECSComponents;
using DigitalLogicConcepts;

internal sealed class SimulatorSystem : ISystem
{
    private readonly Dictionary<uint, Node> SimulationNodes = new Dictionary<uint, Node>();
    private readonly ComponentDictionary Components;
    private readonly List<Entity> Entities = new List<Entity>();
    public ulong SimulationTime {get; private set;}

    #region Initialization

    public SimulatorSystem(Dictionary<uint, Node> SimulationNodes, ComponentDictionary Components, List<Entity> Entities, CloneContext? Context = null)
    {
        ArgumentNullException.ThrowIfNull(Components);

        if (Context == null)
        {
            Context = new CloneContext();
        }

        foreach (KeyValuePair<uint, Node> node in SimulationNodes)
        {
            if (node.Key != node.Value.ID)
            {
                throw new ArgumentException($"Node ID {node.Value.ID} does not match its dictionary key {node.Key}.", nameof(SimulationNodes));
            }

            this.SimulationNodes.Add(node.Key, Context.CloneSelf(node.Value));
        }

        this.Components = Context.CloneSelf(Components);
        this.SimulationTime = 0;

        foreach (Entity entity in Entities)
        {
            this.Entities.Add(Context.CloneSelf(entity));
        }

        Initialize();
    }

    private void Initialize()
    {
        foreach (Entity entity in Entities)
        {
            switch (entity.Type)
            {
                case EntityType.LogicDevice:
                {
                    DoLogicDevice(entity.ID);
                    break;
                }
                case EntityType.Wire:
                {
                    DoWire(entity.ID);
                    break;
                }
            }
        }

        foreach (KeyValuePair<uint, Node> node in SimulationNodes)
        {
            DummyNodes.Add(node.Key, new DummyNode(node.Value.ID, node.Value.State));

            if (node.Value.DriverPins.Count == 0)
            {
                NodesWithNoDrivers.Add(node.Key, node.Value);
            }
        }
    }

    #endregion

    #region Expose simulation State

    /*
        Nodes that have no drivers in the simulation are the only nodes which values can be changed externally,
            and are considered to be input nodes for the simulation.
        All other nodes are driven by the simulation and cannot be changed externally, but they are exposed
            through dummy nodes, which allows the simulation to communicate the state of the node to the outside world.
    */

    private readonly Dictionary<uint, Node> NodesWithNoDrivers = new Dictionary<uint, Node>();

    public Node GetInputNode(uint ID)
    {
        if (NodesWithNoDrivers.TryGetValue(ID, out Node? node) == false)
        {
            throw new ArgumentException("Provided ID does not represent an input node in the simulation.", nameof(ID));
        }

        if (node == null)
        {
            throw new InvalidProgramException("An error occurred during initialization. The input node for the provided ID is null, which should never happen.");
        }

        return node;
    }

    public void UpdateInputNodes()
    {
        HashSet<Entity> affectedEntities = new HashSet<Entity>();
        foreach (KeyValuePair<uint, Node> pair in NodesWithNoDrivers)
        {
            Node node = pair.Value;
            foreach (Entity entity in node.ConsumerEntities)
            {
                affectedEntities.Add(entity);
            }
        }

        foreach (Entity entity in affectedEntities)
        {
            switch (entity.Type)
            {
                case EntityType.LogicDevice:
                {
                    DoLogicDevice(entity.ID);
                    break;
                }
                case EntityType.Wire:
                {
                    DoWire(entity.ID);
                    break;
                }
            }
        }
    }

    private readonly Dictionary<uint, DummyNode> DummyNodes = new Dictionary<uint, DummyNode>();

    public DummyNode GetDummyNode(uint ID)
    {
        if (DummyNodes.TryGetValue(ID, out DummyNode? node) == false)
        {
            throw new ArgumentException("Provided ID does not represent a node in the simulation.", nameof(ID));
        }

        if (node == null)
        {
            throw new InvalidProgramException("An error occurred during initialization. The dummy node for the provided ID is null, which should never happen.");
        }

        return node;
    }

    #endregion

    #region Advancing Simulation Time

    private readonly PriorityQueue<SignalEvent, ulong> EventQueue = new PriorityQueue<SignalEvent, ulong>();
    private readonly Dictionary<Pin, ulong> ActiveTransitions = new Dictionary<Pin, ulong>();

    public bool TryAdvanceToNextEvent()
    {
        if (EventQueue.TryPeek(out _, out ulong eventArrival) == false)
        {
            return false;
        }

        return TryAdvanceByPs((eventArrival - SimulationTime));
    }

    public bool TryAdvanceByPs(ulong Picoseconds = 1)
    {
        if (Picoseconds == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(Picoseconds), "Simulated time cannot be 0.");
        }

        if (EventQueue.TryPeek(out _, out _) == false)
        {
            return false;
        }

        ulong targetTime = (SimulationTime + Picoseconds);
        while (EventQueue.TryPeek(out _, out ulong eventArrival) && eventArrival <= targetTime)
        {
            if (eventArrival < SimulationTime)
            {
                throw new InvalidOperationException("The event queue contains an event earlier than the simulation time.");
            }

            SimulationTime = eventArrival;
            List<SignalEvent> concurrentEvents = new List<SignalEvent>();

            do
            {
                concurrentEvents.Add(EventQueue.Dequeue());
            }
            while (EventQueue.TryPeek(out _, out ulong nextArrival) && nextArrival == eventArrival);

            foreach (SignalEvent signal in concurrentEvents)
            {
                if (signal.Kind != SignalEventKind.LogicTransitionStart)
                {
                    continue;
                }

                if ((ActiveTransitions.TryGetValue(signal.Driver, out ulong activeTransition) == false) ||
                (signal.TransitionID > activeTransition))
                {
                    ActiveTransitions[signal.Driver] = signal.TransitionID;
                }
            }

            Dictionary<Pin, LogicState> driverStates = new Dictionary<Pin, LogicState>();
            foreach (SignalEvent signal in concurrentEvents)
            {
                if ((signal.Kind == SignalEventKind.LogicTransitionEnd) &&
                ((ActiveTransitions.TryGetValue(signal.Driver, out ulong activeTransition) == false) ||
                activeTransition != signal.TransitionID))
                {
                    continue;
                }

                AddDriverState(driverStates, signal.Driver, signal.State);
            }

            HashSet<Entity> affectedEntities = new HashSet<Entity>();
            foreach (KeyValuePair<Pin, LogicState> driverState in driverStates)
            {
                Pin driver = driverState.Key;
                LogicState state = driverState.Value;

                foreach (Node node in driver.ConnectedNodes)
                {
                    node.SetState(driver, state);
                    DummyNodes[node.ID].State = node.State;

                    foreach (Entity entity in node.ConsumerEntities)
                    {
                        affectedEntities.Add(entity);
                    }
                }
            }

            foreach (Entity entity in affectedEntities)
            {
                switch (entity.Type)
                {
                    case EntityType.LogicDevice:
                    {
                        DoLogicDevice(entity.ID);
                        break;
                    }
                    case EntityType.Wire:
                    {
                        DoWire(entity.ID);
                        break;
                    }
                }
            }
        }

        SimulationTime = targetTime;
        return true;
    }

    private enum SignalEventKind
    {
        WireSignal,
        LogicTransitionStart,
        LogicTransitionEnd
    }

    private readonly record struct SignalEvent
    {
        public readonly Pin Driver;
        public readonly LogicState State;
        public readonly SignalEventKind Kind;
        public readonly ulong TransitionID;

        public SignalEvent(Pin Driver, LogicState State, SignalEventKind Kind, ulong TransitionID)
        {
            ArgumentNullException.ThrowIfNull(Driver);

            this.Driver = Driver;
            this.State = State;
            this.Kind = Kind;
            this.TransitionID = TransitionID;
        }
    }

    private static void AddDriverState(Dictionary<Pin, LogicState> DriverStates, Pin Driver, LogicState State)
    {
        if (DriverStates.TryGetValue(Driver, out LogicState previousState) == false)
        {
            DriverStates.Add(Driver, State);
        }
        else if (previousState != State)
        {
            DriverStates[Driver] = LogicState.Unknown;
        }
    }

    private void ScheduleEvent(ulong ArrivalTime, Pin Driver, LogicState State, SignalEventKind Kind, ulong TransitionID)
    {
        EventQueue.Enqueue(new SignalEvent(Driver, State, Kind, TransitionID), ArrivalTime);
    }

    #endregion

    #region Entity specific logic

    private ulong NextTransitionID = 0;

    private void DoLogicDevice(uint ID)
    {
        ulong propagation = Components.TransmissionDelay[ID].Delay;
        ulong riseFall = Components.RiseFallDelay[ID].Delay;

        ImmutableArray<Node> inputNodes = Components.InputNodes[ID].Inputs;
        LogicState[] inputStates = new LogicState[inputNodes.Length];
        for (int i = 0; i < inputNodes.Length; i++)
        {
            inputStates[i] = inputNodes[i].State;
        }

        ImmutableArray<Pin> outputPins = Components.OutputPins[ID].Outputs;
        LogicState[] outputStates = new LogicState[outputPins.Length];
        Components.Logic[ID].Mapping(inputStates, outputStates);

        for (int i = 0; i < outputPins.Length; i++)
        {
            Pin outputPin = outputPins[i];
            LogicState outputState = outputStates[i];

            if (outputPin.LastSignal != outputState)
            {
                outputPin.LastSignal = outputState;

                ulong transitionID = NextTransitionID;
                NextTransitionID++;

                ulong unknownArrival = (SimulationTime + riseFall);
                ulong outputArrival = (unknownArrival + propagation);

                ScheduleEvent(unknownArrival, outputPin, LogicState.Unknown, SignalEventKind.LogicTransitionStart, transitionID);
                ScheduleEvent(outputArrival, outputPin, outputState, SignalEventKind.LogicTransitionEnd, transitionID);
            }
        }
    }

    private void DoWire(uint ID)
    {
        ulong propagation = Components.TransmissionDelay[ID].Delay;
        LogicState inputState = Components.InputNodes[ID].Inputs[0].State;
        Pin outputPin = Components.OutputPins[ID].Outputs[0];

        if (outputPin.LastSignal != inputState)
        {
            outputPin.LastSignal = inputState;
            ulong outputArrival = (SimulationTime + propagation);
            ScheduleEvent(outputArrival, outputPin, inputState, SignalEventKind.WireSignal, 0);
        }
    }

    #endregion
}
