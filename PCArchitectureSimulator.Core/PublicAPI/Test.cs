// Done by Copilot for expedience.
// Review later and rewrite.

namespace PCArchitectureSimulator.Core.PublicAPI;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Text;

using DigitalLogicConcepts;
using ECSComponents;
using ECSEntities;
using ECSSystems;

/// <summary>
/// This class is used for testing purposes and should not be used in production code.
/// </summary>
public static class Test
{
    // Wire delays are computed in picoseconds from lengths measured in millimeters.
    private const double PropagationRatePicosecondsPerMillimeter = 7.5;

    // RGB values used for logic states and for blending wires with different endpoint states.
    private static readonly RgbColor UnknownColor = new RgbColor(255, 0, 0);
    private static readonly RgbColor HighImpedanceColor = new RgbColor(64, 64, 64);
    private static readonly RgbColor LowColor = new RgbColor(0, 0, 255);
    private static readonly RgbColor HighColor = new RgbColor(0, 255, 0);

    /// <summary>
    /// Runs an interactive NAND SR-latch simulation in the console.
    /// </summary>
    public static void Run()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.WriteLine("NAND SR-latch test setup (simulation time is shown in ns).");

        SimulationConfiguration configuration = ReadConfiguration();
        LatchSimulation simulation = CreateSimulation(configuration);
        SavepointSystem savepoints = new SavepointSystem(simulation.System);
        Dictionary<ulong, SavepointSystem> savepointOwners = new Dictionary<ulong, SavepointSystem>();
        Dictionary<ulong, ExternalInputStates> savedExternalInputs = new Dictionary<ulong, ExternalInputStates>();

        while (true)
        {
            Draw(simulation, configuration);
            Console.WriteLine("1) Change R   2) Change S   3) Advance to next event   4) Reset");
            Console.WriteLine("5) Save current timestamp   6) Restore saved timestamp   0) Exit");
            Console.Write("Select an option: ");

            string? option = Console.ReadLine();
            if (option == null || option == "0")
            {
                return;
            }

            switch (option)
            {
                case "1":
                {
                    ToggleInput(simulation, LatchSimulation.RNodeID);
                    break;
                }
                case "2":
                {
                    ToggleInput(simulation, LatchSimulation.SNodeID);
                    break;
                }
                case "3":
                {
                    if (simulation.System.TryAdvanceToNextEvent() == false)
                    {
                        Console.WriteLine("There are no pending events.");
                        WaitForEnter();
                    }

                    break;
                }
                case "4":
                {
                    simulation = CreateSimulation(configuration);
                    savepoints = new SavepointSystem(simulation.System);
                    savepointOwners.Clear();
                    savedExternalInputs.Clear();
                    break;
                }
                case "5":
                {
                    ulong timestamp = simulation.System.SimulationTime;
                    if (savepointOwners.ContainsKey(timestamp))
                    {
                        Console.WriteLine("A savepoint already exists at this timestamp.");
                    }
                    else
                    {
                        ExternalInputStates inputStates = simulation.DetachExternalInputs();
                        bool saved;
                        try
                        {
                            saved = savepoints.TrySaveCurrentTimestamp();
                        }
                        finally
                        {
                            simulation.ReattachExternalInputs(inputStates);
                        }

                        if (saved == false)
                        {
                            Console.WriteLine("A savepoint already exists at this timestamp.");
                        }
                        else
                        {
                            if (savepointOwners.TryAdd(timestamp, savepoints) == false)
                            {
                                throw new InvalidOperationException($"A savepoint at {timestamp} ps was registered more than once.");
                            }

                            savedExternalInputs.Add(timestamp, inputStates);
                            Console.WriteLine($"Saved timestamp {timestamp} ps.");
                        }
                    }

                    WaitForEnter();
                    break;
                }
                case "6":
                {
                    if (savedExternalInputs.Count == 0)
                    {
                        Console.WriteLine("There are no saved timestamps.");
                        WaitForEnter();
                        break;
                    }

                    List<ulong> timestamps = new List<ulong>(savedExternalInputs.Keys);
                    timestamps.Sort();
                    Console.WriteLine("Saved timestamps (ps):");
                    foreach (ulong timestamp in timestamps)
                    {
                        Console.WriteLine($"  {timestamp}");
                    }

                    Console.Write("Enter a saved timestamp in ps (or press Enter to cancel): ");
                    string? input = Console.ReadLine();
                    if (string.IsNullOrWhiteSpace(input))
                    {
                        break;
                    }

                    if (ulong.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out ulong selectedTimestamp) == false ||
                    savepointOwners.TryGetValue(selectedTimestamp, out SavepointSystem? owner) == false ||
                    savedExternalInputs.TryGetValue(selectedTimestamp, out ExternalInputStates inputStates) == false)
                    {
                        Console.WriteLine("Choose one of the listed saved timestamps.");
                        WaitForEnter();
                        break;
                    }

                    SimulatorSystem? savedSimulation = owner.GetSavedTimestamp(selectedTimestamp);
                    if (savedSimulation == null)
                    {
                        throw new InvalidOperationException($"The savepoint at {selectedTimestamp} ps is missing from its savepoint system.");
                    }

                    simulation = LatchSimulation.Restore(savedSimulation, inputStates);
                    savepoints = new SavepointSystem(simulation.System);
                    break;
                }
                default:
                {
                    Console.WriteLine("Choose 1, 2, 3, 4, 5, 6, or 0.");
                    WaitForEnter();
                    break;
                }
            }
        }
    }

    // Gather editable values before creating the circuit; gate delays are converted from ns to ps.
    private static SimulationConfiguration ReadConfiguration()
    {
        uint internalPropagationDelayPs = ReadDelayPicoseconds("NAND internal propagation delay (ns)", 2m);
        uint inputCapacitancePf = ReadPositiveUInt("NAND input capacitance (pF)", 5);
        uint outputResistanceOhms = ReadPositiveUInt("NAND output resistance (ohm)", 30);
        double feedbackLengthMm = (double)ReadPositiveDecimal("Q/Qn feedback wire length (mm)", 9m);
        double inputLengthMm = (double)ReadPositiveDecimal("R/S input wire length (mm)", 100m);

        return new SimulationConfiguration
        (
            internalPropagationDelayPs,
            inputCapacitancePf,
            outputResistanceOhms,
            feedbackLengthMm,
            inputLengthMm
        );
    }

    private static uint ReadDelayPicoseconds(string Prompt, decimal DefaultNanoseconds)
    {
        while (true)
        {
            decimal nanoseconds = ReadPositiveDecimal(Prompt, DefaultNanoseconds);
            decimal picoseconds = decimal.Round(nanoseconds * 1000m, 0, MidpointRounding.ToEven);

            if (picoseconds < 1)
            {
                Console.WriteLine("The delay must be at least 1 ps.");
                continue;
            }

            if (picoseconds > uint.MaxValue)
            {
                Console.WriteLine($"The delay cannot exceed {uint.MaxValue} ps.");
                continue;
            }

            return (uint)picoseconds;
        }
    }

    private static uint ReadPositiveUInt(string Prompt, uint DefaultValue)
    {
        while (true)
        {
            Console.Write($"{Prompt} [{DefaultValue.ToString(CultureInfo.InvariantCulture)}]: ");
            string? input = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(input))
            {
                return DefaultValue;
            }

            if (uint.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out uint value) && value > 0)
            {
                return value;
            }

            Console.WriteLine("Enter a positive whole number.");
        }
    }

    private static decimal ReadPositiveDecimal(string Prompt, decimal DefaultValue)
    {
        while (true)
        {
            Console.Write($"{Prompt} [{DefaultValue.ToString(CultureInfo.InvariantCulture)}]: ");
            string? input = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(input))
            {
                return DefaultValue;
            }

            if (decimal.TryParse(input, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal value) && value > 0)
            {
                return value;
            }

            Console.WriteLine("Enter a finite number greater than zero.");
        }
    }

    // Build the two cross-coupled NAND gates, their feedback/input wires, and a fresh simulator instance.
    private static LatchSimulation CreateSimulation(SimulationConfiguration Configuration)
    {
        Dictionary<uint, Node> nodes = new Dictionary<uint, Node>();
        Node r = AddNode(nodes, LatchSimulation.RNodeID, LogicState.High);
        Node s = AddNode(nodes, LatchSimulation.SNodeID, LogicState.High);
        Node rInput = AddNode(nodes, LatchSimulation.RInputNodeID, LogicState.High);
        Node sInput = AddNode(nodes, LatchSimulation.SInputNodeID, LogicState.High);
        Node qFeedback = AddNode(nodes, LatchSimulation.QFeedbackNodeID, LogicState.HighImpedance);
        Node qnFeedback = AddNode(nodes, LatchSimulation.QnFeedbackNodeID, LogicState.HighImpedance);
        Node q = AddNode(nodes, LatchSimulation.QNodeID, LogicState.Unknown);
        Node qn = AddNode(nodes, LatchSimulation.QnNodeID, LogicState.Unknown);

        ComponentDictionary components = new ComponentDictionary();
        List<Entity> entities = new List<Entity>();
        EntityManager manager = new EntityManager(components, entities);

        manager.CreateLogicDevice
        (
            MakeInputs(sInput, qnFeedback, Configuration.InputCapacitancePf, Configuration.InternalPropagationDelayPs),
            MakeOutputs(q, Configuration.OutputResistanceOhms, LogicState.Unknown),
            LogicFunctions.NAND
        );
        manager.CreateLogicDevice
        (
            MakeInputs(rInput, qFeedback, Configuration.InputCapacitancePf, Configuration.InternalPropagationDelayPs),
            MakeOutputs(qn, Configuration.OutputResistanceOhms, LogicState.Unknown),
            LogicFunctions.NAND
        );

        manager.CreateWire
        (
            Configuration.FeedbackLengthMm,
            MakeWireInput(q),
            MakeWireOutput(qFeedback),
            PropagationRatePicosecondsPerMillimeter
        );
        manager.CreateWire
        (
            Configuration.FeedbackLengthMm,
            MakeWireInput(qn),
            MakeWireOutput(qnFeedback),
            PropagationRatePicosecondsPerMillimeter
        );
        manager.CreateWire
        (
            Configuration.InputLengthMm,
            MakeWireInput(r),
            MakeWireOutput(rInput, LogicState.High),
            PropagationRatePicosecondsPerMillimeter
        );
        manager.CreateWire
        (
            Configuration.InputLengthMm,
            MakeWireInput(s),
            MakeWireOutput(sInput, LogicState.High),
            PropagationRatePicosecondsPerMillimeter
        );

        SimulatorSystem simulator = new SimulatorSystem(nodes, components, entities);
        Node simulatedR = simulator.GetInputNode(LatchSimulation.RNodeID);
        Node simulatedS = simulator.GetInputNode(LatchSimulation.SNodeID);
        OutputPin rDriver = AttachInputDriver(simulatedR);
        OutputPin sDriver = AttachInputDriver(simulatedS);
        return new LatchSimulation(simulator, simulatedR, rDriver, simulatedS, sDriver);
    }

    private static OutputPin AttachInputDriver(Node InputNode)
    {
        // Attach after initialization so UpdateInputNodes keeps treating this as an external input.
        OutputPin driver = new OutputPin(ImmutableArray.Create(InputNode), null, InputNode.State);
        InputNode.DriverPins.Add(driver, InputNode.State);
        InputNode.SetState(driver, InputNode.State);
        return driver;
    }

    // These small builders keep node and component construction consistent across the latch wiring.
    private static Node AddNode(Dictionary<uint, Node> Nodes, uint ID, LogicState InitialState)
    {
        Node node = new Node(ID, InitialState);
        Nodes.Add(ID, node);
        return node;
    }

    private static ComponentInputs MakeInputs(Node First, Node Second, uint InputCapacitancePf, uint InternalDelayPs)
    {
        return new ComponentInputs
        (
            ImmutableArray.Create
            (
                new InputPin(First, InputCapacitancePf),
                new InputPin(Second, InputCapacitancePf)
            ),
            InternalDelayPs
        );
    }

    private static ComponentOutputs MakeOutputs(Node ConnectedNode, uint DrivingResistanceOhms, LogicState InitialSignal = LogicState.HighImpedance)
    {
        OutputPin pin = new OutputPin(ImmutableArray.Create(ConnectedNode), DrivingResistanceOhms, InitialSignal);
        return new ComponentOutputs(ImmutableArray.Create(pin));
    }

    private static InputPin MakeWireInput(Node SourceNode)
    {
        return new InputPin(SourceNode, null);
    }

    private static OutputPin MakeWireOutput(Node ConnectedNode, LogicState InitialSignal = LogicState.HighImpedance)
    {
        return new OutputPin(ImmutableArray.Create(ConnectedNode), null, InitialSignal);
    }

    private static void ToggleInput(LatchSimulation Simulation, uint NodeID)
    {
        Simulation.ToggleInput(NodeID);
    }

    // Redraw the current circuit, showing each gate's two input paths, output, and cross-feedback.
    private static void Draw(LatchSimulation Simulation, SimulationConfiguration Configuration)
    {
        if (Console.IsOutputRedirected == false)
        {
            Console.Clear();
        }

        DrawLegend();
        Console.WriteLine();
        Console.WriteLine
        (
            $"NAND SR-latch | time {((decimal)Simulation.System.SimulationTime / 1000m).ToString("0.###", CultureInfo.InvariantCulture)} ns"
        );
        Console.WriteLine
        (
            $"NAND internal delay {FormatNumber(Configuration.InternalPropagationDelayPs / 1000m)} ns | " +
            $"input capacitance {Configuration.InputCapacitancePf} pF | " +
            $"output resistance {Configuration.OutputResistanceOhms} ohm | " +
            $"wire speed {FormatNumber(PropagationRatePicosecondsPerMillimeter)} ps/mm"
        );
        Console.WriteLine();

        LogicState r = Simulation.System.GetInputNode(LatchSimulation.RNodeID).State;
        LogicState s = Simulation.System.GetInputNode(LatchSimulation.SNodeID).State;
        LogicState rInput = Simulation.System.GetDummyNode(LatchSimulation.RInputNodeID).State;
        LogicState sInput = Simulation.System.GetDummyNode(LatchSimulation.SInputNodeID).State;
        LogicState qFeedback = Simulation.System.GetDummyNode(LatchSimulation.QFeedbackNodeID).State;
        LogicState qnFeedback = Simulation.System.GetDummyNode(LatchSimulation.QnFeedbackNodeID).State;
        LogicState q = Simulation.System.GetDummyNode(LatchSimulation.QNodeID).State;
        LogicState qn = Simulation.System.GetDummyNode(LatchSimulation.QnNodeID).State;

        Console.WriteLine("NAND A (output Q)");
        DrawConnection("S external", s, $" {FormatNumber(Configuration.InputLengthMm)} mm ", sInput, "A.S input");
        DrawConnection("Qn from B", qn, $" {FormatNumber(Configuration.FeedbackLengthMm)} mm ", qnFeedback, "A.Qn feedback");
        Console.Write("  A.S + A.Qn ──> [NAND A] ──> ");
        DrawNode("Q", q);
        Console.WriteLine();
        Console.WriteLine();

        Console.WriteLine("NAND B (output Qn)");
        DrawConnection("R external", r, $" {FormatNumber(Configuration.InputLengthMm)} mm ", rInput, "B.R input");
        DrawConnection("Q from A", q, $" {FormatNumber(Configuration.FeedbackLengthMm)} mm ", qFeedback, "B.Q feedback");
        Console.Write("  B.R + B.Q ──> [NAND B] ──> ");
        DrawNode("Qn", qn);
        Console.WriteLine();
        Console.WriteLine();
        Console.WriteLine("Cross-feedback: Q from NAND A feeds NAND B; Qn from NAND B feeds NAND A.");
    }

    // Render node states as colored circles and tint each wire from its current source/destination states.
    private static void DrawLegend()
    {
        Console.Write("State colors: ");
        DrawNode("Unknown", LogicState.Unknown);
        Console.Write("   ");
        DrawNode("High-Z", LogicState.HighImpedance);
        Console.Write("   ");
        DrawNode("0", LogicState.Low);
        Console.Write("   ");
        DrawNode("1", LogicState.High);
        Console.WriteLine();
    }

    private static void DrawConnection(string Label, LogicState Source, string Length, LogicState Destination, string DestinationLabel)
    {
        Console.Write("  ");
        DrawNode(Label.Trim(), Source);
        Console.Write(" ");
        DrawWire(Source, Destination, Length);
        Console.Write(" ");
        DrawNode(DestinationLabel, Destination);
        Console.WriteLine();
    }

    private static void DrawNode(string Label, LogicState State)
    {
        WriteColor("●", GetStateColor(State));
        Console.Write($" {Label} [{GetStateText(State)}]");
    }

    private static void DrawWire(LogicState Source, LogicState Destination, string Length)
    {
        RgbColor color = Source == Destination
            ? GetStateColor(Source)
            : Blend(GetStateColor(Source), GetStateColor(Destination));

        WriteColor($"──[{Length}]──", color);
    }

    private static RgbColor GetStateColor(LogicState State)
    {
        return State switch
        {
            LogicState.Unknown => UnknownColor,
            LogicState.HighImpedance => HighImpedanceColor,
            LogicState.Low => LowColor,
            LogicState.High => HighColor,
            _ => throw new ArgumentOutOfRangeException(nameof(State))
        };
    }

    private static string GetStateText(LogicState State)
    {
        return State switch
        {
            LogicState.Unknown => "Unknown",
            LogicState.HighImpedance => "High-Z",
            LogicState.Low => "0",
            LogicState.High => "1",
            _ => throw new ArgumentOutOfRangeException(nameof(State))
        };
    }

    private static RgbColor Blend(RgbColor First, RgbColor Second)
    {
        return new RgbColor
        (
            (byte)((First.Red + Second.Red) / 2),
            (byte)((First.Green + Second.Green) / 2),
            (byte)((First.Blue + Second.Blue) / 2)
        );
    }

    private static void WriteColor(string Text, RgbColor Color)
    {
        Console.Write($"\u001b[38;2;{Color.Red};{Color.Green};{Color.Blue}m{Text}\u001b[0m");
    }

    private static void WaitForEnter()
    {
        Console.Write("Press Enter to continue...");
        Console.ReadLine();
    }

    private static string FormatNumber(double Value)
    {
        return Value.ToString("0.###", CultureInfo.InvariantCulture);
    }

    private static string FormatNumber(decimal Value)
    {
        return Value.ToString("0.###", CultureInfo.InvariantCulture);
    }

    // Keep setup values for the active run so reset can rebuild the circuit with the same configuration.
    private readonly record struct SimulationConfiguration
    (
        uint InternalPropagationDelayPs,
        uint InputCapacitancePf,
        uint OutputResistanceOhms,
        double FeedbackLengthMm,
        double InputLengthMm
    );

    private readonly record struct ExternalInputStates(LogicState R, LogicState S);

    private readonly record struct RgbColor(byte Red, byte Green, byte Blue);

    // Own the simulator's external input drivers and apply toggles before asking the simulator to update consumers.
    private sealed class LatchSimulation(SimulatorSystem System, Node RNode, OutputPin RDriver, Node SNode, OutputPin SDriver)
    {
        public const uint RNodeID = 1;
        public const uint SNodeID = 2;
        public const uint RInputNodeID = 3;
        public const uint SInputNodeID = 4;
        public const uint QFeedbackNodeID = 5;
        public const uint QnFeedbackNodeID = 6;
        public const uint QNodeID = 7;
        public const uint QnNodeID = 8;

        public SimulatorSystem System { get; } = System;

        public void ToggleInput(uint NodeID)
        {
            Node node;
            OutputPin driver;

            if (NodeID == RNodeID)
            {
                node = RNode;
                driver = RDriver;
            }
            else if (NodeID == SNodeID)
            {
                node = SNode;
                driver = SDriver;
            }
            else
            {
                throw new ArgumentOutOfRangeException(nameof(NodeID));
            }

            LogicState next = node.State == LogicState.High ? LogicState.Low : LogicState.High;
            driver.LastSignal = next;
            node.SetState(driver, next);
            System.UpdateInputNodes();
        }

        public ExternalInputStates DetachExternalInputs()
        {
            if (RNode.DriverPins.ContainsKey(RDriver) == false || SNode.DriverPins.ContainsKey(SDriver) == false)
            {
                throw new InvalidOperationException("The external R/S input drivers are not attached.");
            }

            ExternalInputStates inputStates = new ExternalInputStates(RNode.State, SNode.State);
            RNode.DriverPins.Remove(RDriver);
            SNode.DriverPins.Remove(SDriver);
            return inputStates;
        }

        public void ReattachExternalInputs(ExternalInputStates InputStates)
        {
            RNode.DriverPins.Add(RDriver, InputStates.R);
            RDriver.LastSignal = InputStates.R;
            RNode.SetState(RDriver, InputStates.R);
            SNode.DriverPins.Add(SDriver, InputStates.S);
            SDriver.LastSignal = InputStates.S;
            SNode.SetState(SDriver, InputStates.S);
        }

        public static LatchSimulation Restore(SimulatorSystem System, ExternalInputStates InputStates)
        {
            Node r = System.GetInputNode(RNodeID);
            Node s = System.GetInputNode(SNodeID);
            OutputPin rDriver = Test.AttachInputDriver(r);
            OutputPin sDriver = Test.AttachInputDriver(s);
            r.SetState(rDriver, InputStates.R);
            rDriver.LastSignal = InputStates.R;
            s.SetState(sDriver, InputStates.S);
            sDriver.LastSignal = InputStates.S;

            return new LatchSimulation(System, r, rDriver, s, sDriver);
        }
    }
}
