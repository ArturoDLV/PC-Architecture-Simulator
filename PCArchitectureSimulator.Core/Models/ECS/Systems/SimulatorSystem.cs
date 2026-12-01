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
    private readonly ComponentDictionary Components;
    private ulong SimulationTime;
    private readonly PriorityQueue<SignalEvent, ulong> EventQueue = new PriorityQueue<SignalEvent, ulong>();
    private readonly Dictionary<Pin, ulong> ActiveTransitions = new Dictionary<Pin, ulong>();
    private ulong NextTransitionID;

    public SimulatorSystem(ComponentDictionary Components)
    {
        ArgumentNullException.ThrowIfNull(Components);

        CloneContext context = new CloneContext();

        this.Components = context.CloneSelf(Components);
        this.SimulationTime = 0;
    }

    public ulong GetSimulationTime()
    {
        return SimulationTime;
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

                ulong unknownArrival = (SimulationTime + propagation);
                ulong outputArrival = (unknownArrival + riseFall);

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
}
