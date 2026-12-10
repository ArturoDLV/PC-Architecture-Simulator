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
    public ulong SimulationTime {get; private set;}
    private readonly Dictionary<uint, Node> SimulationNodes = new Dictionary<uint, Node>();
    private readonly ComponentDictionary Components;
    private readonly List<Entity> Entities = new List<Entity>();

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
    
    /// <summary>
    /// Takes a snapshot of the provided SimulatorSystem at this particular moment in time,
    ///     and creates a new SimulatorSystem with the same state.
    /// This is not a deep clone of the provided SimulatorSystem, but rather a snapshot of its current state.
    /// Everything that is mutable in the provided SimulatorSystem is deep cloned,
    ///     while everything that is immutable is copied directly.
    /// </summary>
    /// <param name="Other">The SimulatorSystem to snapshot.</param>
    /// <returns>A new SimulatorSystem with the same state as the provided one.</returns>
    /// <exception cref="ArgumentException"></exception>
    public SimulatorSystem(SimulatorSystem Other)
    {
        ArgumentNullException.ThrowIfNull(Other);
        CloneContext context = new CloneContext();

        // Copied directly
        this.SimulationTime = Other.SimulationTime;
        this.Entities = Other.Entities;
        this.outputsRiseFallDelay = Other.outputsRiseFallDelay;
        this.iBuff = Other.iBuff;
        this.oBuff = Other.oBuff;
        this.NextTransitionID = Other.NextTransitionID;

        // Deep clones
        foreach (KeyValuePair<uint, Node> node in Other.SimulationNodes)
        {
            if (node.Key != node.Value.ID)
            {
                throw new ArgumentException("The provided SimulatorSystem has a mismatch between node keys and values.", nameof(Other));
            }

            this.SimulationNodes.Add(node.Key, context.CloneSelf(node.Value));
        }

        this.Components = context.CloneSelf(Other.Components);

        foreach (KeyValuePair<uint, Node> node in SimulationNodes)
        {
            DummyNodes.Add(node.Key, new DummyNode(node.Value.ID, node.Value.State, node.Value.Name));

            if (node.Value.Name == null)
            {
                continue;
            }

            NodesWithNoDrivers.Add(node.Value.Name, node.Value);
        }

        foreach (KeyValuePair<Node, OutputPin> dummyDriver in Other.DummyDrivers)
        {
            this.DummyDrivers.Add(context.CloneSelf(dummyDriver.Key), context.CloneSelf(dummyDriver.Value));
        }

        foreach (KeyValuePair<OutputPin, ulong> activeTransition in Other.ActiveTransitions)
        {
            this.ActiveTransitions.Add(context.CloneSelf(activeTransition.Key), activeTransition.Value);
        }

        foreach((SignalEvent, ulong) signalEvent in Other.EventQueue.UnorderedItems)
        {
            this.EventQueue.Enqueue(context.CloneSelf(signalEvent.Item1), signalEvent.Item2);
        }
    }

    private readonly Dictionary<uint, LogicState[]> iBuff = new Dictionary<uint, LogicState[]>();
    private readonly Dictionary<uint, LogicState[]> oBuff = new Dictionary<uint, LogicState[]>();
    private readonly Dictionary<uint, ImmutableArray<uint>> outputsRiseFallDelay = new Dictionary<uint, ImmutableArray<uint>>();

    private void Initialize()
    {
        // Cache the rise/fall delay for every output/inputs network
        foreach (Entity entity in Entities)
        {
            if (entity.Type != EntityType.LogicDevice)
            {
                continue;
            }

            ImmutableArray<OutputPin> outputPins = Components.OutputPins[entity.ID].Outputs;
            uint[] riseFallDelays = new uint[outputPins.Length];

            for (int i = 0; i < outputPins.Length; i++)
            {
                OutputPin outputPin = outputPins[i];
                uint loadCapacitance = CalculateLoadCapacitance(outputPin);

                if (outputPin.DrivingResistance == null)
                {
                    throw new InvalidOperationException("Output pin has a null driving resistance, which should never happen.");
                }

                double aux = Math.Round(outputPin.DrivingResistance.Value * loadCapacitance * GlobalConstants.RiseFallConstant, MidpointRounding.ToEven);
                uint riseFallDelay = (uint)Math.Max(aux, 1);
                riseFallDelays[i] = riseFallDelay;
            }

            ImmutableArray<uint> riseFallDelaysImm = ImmutableArray.Create(riseFallDelays);
            outputsRiseFallDelay[entity.ID] = riseFallDelaysImm;
        }

        // Make buffers
        foreach (Entity entity in Entities)
        {
            if (Components.Logic.ContainsKey(entity.ID) == false)
            {
                continue;
            }

            ImmutableArray<InputPin> inputPins = Components.InputNodes[entity.ID].Inputs;
            iBuff[entity.ID] = new LogicState[inputPins.Length];

            ImmutableArray<OutputPin> outputPins = Components.OutputPins[entity.ID].Outputs;
            oBuff[entity.ID] = new LogicState[outputPins.Length];
        }

        // Get initial events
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

        // Determine which nodes have no drivers, and create dummy nodes for all nodes in the simulation
        foreach (KeyValuePair<uint, Node> node in SimulationNodes)
        {
            DummyNodes.Add(node.Key, new DummyNode(node.Value.ID, node.Value.State, node.Value.Name));

            if (node.Value.DriverPins.Count == 0)
            {
                if (node.Value.Name == null)
                {
                    throw new InvalidOperationException("A node with no drivers has a null name, which should never happen.");
                }

                NodesWithNoDrivers.Add(node.Value.Name, node.Value);

                OutputPin dummyDriver = new OutputPin(ImmutableArray.Create([node.Value]), null);
                node.Value.DriverPins.Add(dummyDriver, LogicState.Unknown);
                DummyDrivers.Add(node.Value, dummyDriver);
            }
        }
    }

    private uint CalculateLoadCapacitance(OutputPin outputPin)
    {
        uint loadCapacitance = 0;
        HashSet<Node> visitedNodes = new HashSet<Node>();
        Stack<Node> nodesToVisit = new Stack<Node>(outputPin.ConnectedNodes);

        while (nodesToVisit.TryPop(out Node? node))
        {
            if (visitedNodes.Add(node) == false)
            {
                continue;
            }

            foreach (Entity consumer in node.ConsumerEntities)
            {
                ImmutableArray<InputPin> inputPins = Components.InputNodes[consumer.ID].Inputs;
                for (int i = 0; i < inputPins.Length; i++)
                {
                    InputPin inputPin = inputPins[i];
                    if (inputPin.SourceNode != node)
                    {
                        continue;
                    }

                    if (consumer.Type == EntityType.Wire)
                    {
                        ImmutableArray<OutputPin> wireOutputs = Components.OutputPins[consumer.ID].Outputs;
                        foreach (OutputPin wireOutput in wireOutputs)
                        {
                            foreach (Node connectedNode in wireOutput.ConnectedNodes)
                            {
                                nodesToVisit.Push(connectedNode);
                            }
                        }
                    }
                    else
                    {
                        if (inputPin.InputCapacitance == null)
                        {
                            throw new InvalidOperationException("A logic input pin has a null input capacitance.");
                        }

                        loadCapacitance += inputPin.InputCapacitance.Value;
                    }
                }
            }
        }

        return loadCapacitance;
    }

    #endregion

    #region Expose simulation State

    /*
        Nodes that have no drivers in the simulation are the only nodes which values can be changed externally,
            and are considered to be input nodes for the simulation.
        All other nodes are driven by the simulation and cannot be changed externally, but they are exposed
            through dummy nodes, which allows the simulation to communicate the state of the node to the outside world.
    */

    private readonly Dictionary<String, Node> NodesWithNoDrivers = new Dictionary<String, Node>();
    private readonly Dictionary<Node, OutputPin> DummyDrivers = new Dictionary<Node, OutputPin>();

    public void UpdateInputNode(String Name, LogicState State)
    {
        if (NodesWithNoDrivers.TryGetValue(Name, out Node? node) == false)
        {
            throw new ArgumentException("Provided name does not represent an input node in the simulation.", nameof(Name));
        }

        if (node == null)
        {
            throw new InvalidProgramException("An error occurred during initialization. The input node for the provided name is null, which should never happen.");
        }

        if (DummyDrivers.TryGetValue(node, out OutputPin? dummyDriver) == false)
        {
            throw new InvalidProgramException("An error occurred during initialization. The dummy driver for the provided node is null, which should never happen.");
        }

        node.SetState(dummyDriver, State);
        DummyNodes[node.ID].State = node.State;

        foreach (Entity entity in node.ConsumerEntities)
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

    public List<uint> GetDummyNodeIDs()
    {
        List<uint> ids = new List<uint>(DummyNodes.Keys);
        return ids;
    }

    #endregion

    #region Advancing Simulation Time

    private readonly PriorityQueue<SignalEvent, ulong> EventQueue = new PriorityQueue<SignalEvent, ulong>();
    private readonly Dictionary<OutputPin, ulong> ActiveTransitions = new Dictionary<OutputPin, ulong>();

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

            Dictionary<OutputPin, LogicState> driverStates = new Dictionary<OutputPin, LogicState>();
            foreach (SignalEvent signal in concurrentEvents)
            {
                if ((signal.Kind == SignalEventKind.LogicTransitionEnd) &&
                (ActiveTransitions.TryGetValue(signal.Driver, out ulong activeTransition) == false ||
                activeTransition != signal.TransitionID))
                {
                    continue;
                }

                AddDriverState(driverStates, signal.Driver, signal.State);
            }

            HashSet<Entity> affectedEntities = new HashSet<Entity>();
            foreach (KeyValuePair<OutputPin, LogicState> driverState in driverStates)
            {
                OutputPin driver = driverState.Key;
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

    private readonly record struct SignalEvent : IDeepCloneable<SignalEvent>
    {
        public readonly OutputPin Driver;
        public readonly LogicState State;
        public readonly SignalEventKind Kind;
        public readonly ulong TransitionID;

        public SignalEvent(OutputPin Driver, LogicState State, SignalEventKind Kind, ulong TransitionID)
        {
            ArgumentNullException.ThrowIfNull(Driver);

            this.Driver = Driver;
            this.State = State;
            this.Kind = Kind;
            this.TransitionID = TransitionID;
        }

        public SignalEvent CloneSelf(CloneContext Context)
        {
            SignalEvent clone = new SignalEvent(Context.CloneSelf(Driver), State, Kind, TransitionID);
            return clone;
        }
    }

    private static void AddDriverState(Dictionary<OutputPin, LogicState> DriverStates, OutputPin Driver, LogicState State)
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

    private void ScheduleEvent(ulong ArrivalTime, OutputPin Driver, LogicState State, SignalEventKind Kind, ulong TransitionID)
    {
        EventQueue.Enqueue(new SignalEvent(Driver, State, Kind, TransitionID), ArrivalTime);
    }

    #endregion

    #region Entity specific logic

    private ulong NextTransitionID = 0;

    private void DoLogicDevice(uint ID)
    {
        ImmutableArray<InputPin> inputPins = Components.InputNodes[ID].Inputs;
        LogicState[] inputStates = iBuff[ID];

        for (int i = 0; i < inputPins.Length; i++)
        {
            Node sourceNode = inputPins[i].SourceNode ?? throw new InvalidOperationException("Input pin has a null SourceNode, which should never happen.");
            inputStates[i] = sourceNode.State;
        }

        ImmutableArray<OutputPin> outputPins = Components.OutputPins[ID].Outputs;
        LogicState[] outputStates = oBuff[ID];

        Components.Logic[ID].Mapping(inputStates, outputStates);

        for (int i = 0; i < outputPins.Length; i++)
        {
            OutputPin outputPin = outputPins[i];
            LogicState outputState = outputStates[i];

            if (outputPin.LastSignal != outputState)
            {
                outputPin.LastSignal = outputState;

                ulong transitionID = NextTransitionID;
                NextTransitionID++;

                uint riseFall = outputsRiseFallDelay[ID][i];
                uint propagation = Components.InputNodes[ID].InternalDelay;

                ulong unknownArrival = (SimulationTime + propagation);
                ulong outputArrival = (unknownArrival + riseFall);

                ScheduleEvent(unknownArrival, outputPin, LogicState.Unknown, SignalEventKind.LogicTransitionStart, transitionID);
                ScheduleEvent(outputArrival, outputPin, outputState, SignalEventKind.LogicTransitionEnd, transitionID);
            }
        }
    }

    private void DoWire(uint ID)
    {
        LogicState inputState = Components.InputNodes[ID].Inputs[0].SourceNode?.State ?? throw new InvalidOperationException("Input pin has a null SourceNode, which should never happen.");
        OutputPin outputPin = Components.OutputPins[ID].Outputs[0];

        if (outputPin.LastSignal != inputState)
        {
            outputPin.LastSignal = inputState;

            uint propagation = Components.InputNodes[ID].InternalDelay;
            ulong outputArrival = (SimulationTime + propagation);
            ScheduleEvent(outputArrival, outputPin, inputState, SignalEventKind.WireSignal, 0);
        }
    }

    #endregion
}