using DigitalLogicConcepts;
using PublicAPI;

CircuitInterface circuit = new CircuitInterface();

circuit.AddToCircuit(new CircuitExpression("#SetWire=Set", 1, 1, 1, 100, 7));
circuit.AddToCircuit(new CircuitExpression("#ResetWire=Reset", 1, 1, 1, 100, 7));
circuit.AddToCircuit(new CircuitExpression("Set%#Q=Qn", 3, 5, 30, 10, 7));
circuit.AddToCircuit(new CircuitExpression("Reset%#Qn=Q", 3, 5, 30, 10, 7));

circuit.BuildCircuit();
circuit.ChangeInput("SetWire", LogicState.Low);
circuit.ChangeInput("ResetWire", LogicState.Low);
circuit.AdvanceToNextEvent();

ulong lastSavedTime = 0;

while (true)
{
    Display();
    ChangeToWhite();
    Console.WriteLine("Current simulation time: " + circuit.GetCurrentSimulationTime().ToString() + " picoseconds\n");

    LogicState setWire = circuit.GetNodeState("SetWire");
    LogicState resetWire = circuit.GetNodeState("ResetWire");
    LogicState set = circuit.GetNodeState("Set");
    LogicState reset = circuit.GetNodeState("Reset");
    LogicState q = circuit.GetNodeState("Q");
    LogicState qn = circuit.GetNodeState("Qn");

    ColorFromLogicState(setWire);
    Console.Write("SW --->");
    ColorFromLogicState(set);
    Console.Write(" S --->");
    ChangeToWhite();
    Console.Write(" |------|\n");

    Console.Write("               |      |");
    ColorFromLogicState(q);
    Console.Write("---> Q\n");
    ChangeToWhite();
    Console.WriteLine("               | SR-L |");
    Console.Write("               |      |");
    ColorFromLogicState(qn);
    Console.Write("---> Qn\n");

    ColorFromLogicState(resetWire);
    Console.Write("RW --->");
    ColorFromLogicState(reset);
    Console.Write(" R --->");
    ChangeToWhite();
    Console.Write(" |------|\n");

    Console.WriteLine();
    ChangeToWhite();
    LineSeparator();
    Console.Write("Enter an option (1-5): ");
    String? option = Console.ReadLine();

    switch (option)
    {
        case "1":
        {
            LogicState newSetState = (setWire == LogicState.Low) ? LogicState.High : LogicState.Low;
            circuit.ChangeInput("SetWire", newSetState);
            continue;
        }
        case "2":
        {
            LogicState newResetState = (resetWire == LogicState.Low) ? LogicState.High : LogicState.Low;
            circuit.ChangeInput("ResetWire", newResetState);
            continue;
        }
        case "3":
        {
            circuit.AdvanceToNextEvent();
            continue;
        }
        case "4":
        {
            lastSavedTime = circuit.GetCurrentSimulationTime();
            circuit.SaveSimulationState();
            continue;
        }
        case "5":
        {
            if (lastSavedTime == 0)
            {
                continue;
            }

            circuit.RestoreSimulationState(lastSavedTime);

            continue;
        }
        default:
        {
            continue;
        }
    }
}

void Display()
{
    Console.Clear();

    ChangeToWhite();
    Console.WriteLine("PC Architecture Simulator");
    Console.WriteLine("NOR SR-Latch test");
    LineSeparator();

    ColorFromLogicState(LogicState.Low);
    Console.Write("Low [0]");
    TabSeparator();
    ColorFromLogicState(LogicState.High);
    Console.Write("High [1]");
    TabSeparator();
    ColorFromLogicState(LogicState.HighImpedance);
    Console.Write("High Impedance [Z]");
    TabSeparator();
    ColorFromLogicState(LogicState.Unknown);
    Console.Write("Unknown [X]\n");
    ChangeToWhite();
    LineSeparator();

    ChangeToWhite();
    Console.WriteLine("Available options:");
    Console.WriteLine("1. Flip S.");
    Console.WriteLine("2. Flip R.");
    Console.WriteLine("3. Advance to next step.");
    Console.WriteLine("4. Save state.");
    Console.WriteLine("5. Load last saved state.");
    LineSeparator();
}

void ChangeToWhite()
{
    Console.ForegroundColor = ConsoleColor.White;
}

void LineSeparator()
{
    for (int i = 0; i < 100; i++)
    {
        Console.Write("-");
    }
    Console.WriteLine();
}

void TabSeparator()
{
    for (int i = 0; i < 4; i++)
    {
        Console.Write(" ");
    }
}

void ColorFromLogicState(LogicState State)
{
    switch (State)
    {
        case LogicState.Low:
        {
            Console.ForegroundColor = ConsoleColor.Red;
            break;
        }
        case LogicState.High:
        {
            Console.ForegroundColor = ConsoleColor.Green;
            break;
        }
        case LogicState.HighImpedance:
        {
            Console.ForegroundColor = ConsoleColor.Gray;
            break;
        }
        case LogicState.Unknown:
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            break;
        }
    }
}