using System;

using ECSComponents;

namespace DigitalLogicConcepts
{

internal static class LogicFunctions
{
    public static readonly ComponentLogic BUFFER = new ComponentLogic("BUFFER", 1, 1, 1, BUFFERMapping);
    private static void BUFFERMapping(ReadOnlySpan<LogicState> Inputs, Span<LogicState> Outputs)
    {
        Outputs[0] = Inputs[0];
        return;
    }

    public static readonly ComponentLogic AND = new ComponentLogic("AND", 2, int.MaxValue, 1, ANDMapping);
    private static void ANDMapping(ReadOnlySpan<LogicState> Inputs, Span<LogicState> Outputs)
    {
        bool hasHighImpedance = false;

        foreach (LogicState input in Inputs)
        {
            if (input == LogicState.Low)
            {
                Outputs[0] = LogicState.Low;
                return;
            }
            
            if (input == LogicState.HighImpedance)
            {
                hasHighImpedance = true;
            }
        }

        Outputs[0] = hasHighImpedance ? LogicState.HighImpedance : LogicState.High;
        return;
    }

    public static readonly ComponentLogic OR = new ComponentLogic("OR", 2, int.MaxValue, 1, ORMapping);
    private static void ORMapping(ReadOnlySpan<LogicState> Inputs, Span<LogicState> Outputs)
    {
        bool hasHighImpedance = false;

        foreach (LogicState input in Inputs)
        {
            if (input == LogicState.High)
            {
                Outputs[0] = LogicState.High;
                return;
            }
            
            if (input == LogicState.HighImpedance)
            {
                hasHighImpedance = true;
            }
        }

        Outputs[0] = hasHighImpedance ? LogicState.HighImpedance : LogicState.Low;
        return;
    }

    public static readonly ComponentLogic NAND = new ComponentLogic("NAND", 2, int.MaxValue, 1, NANDMapping);
    private static void NANDMapping(ReadOnlySpan<LogicState> Inputs, Span<LogicState> Outputs)
    {
        bool hasHighImpedance = false;

        foreach (LogicState input in Inputs)
        {
            if (input == LogicState.Low)
            {
                Outputs[0] = LogicState.High;
                return;
            }
            
            if (input == LogicState.HighImpedance)
            {
                hasHighImpedance = true;
            }
        }

        Outputs[0] = hasHighImpedance ? LogicState.HighImpedance : LogicState.Low;
        return;
    }

    public static readonly ComponentLogic NOR = new ComponentLogic("NOR", 2, int.MaxValue, 1, NORMapping);
    private static void NORMapping(ReadOnlySpan<LogicState> Inputs, Span<LogicState> Outputs)
    {
        bool hasHighImpedance = false;

        foreach (LogicState input in Inputs)
        {
            if (input == LogicState.High)
            {
                Outputs[0] = LogicState.Low;
                return;
            }
            
            if (input == LogicState.HighImpedance)
            {
                hasHighImpedance = true;
            }
        }

        Outputs[0] = hasHighImpedance ? LogicState.HighImpedance : LogicState.High;
        return;
    }

    public static readonly ComponentLogic NOT = new ComponentLogic("NOT", 1, 1, 1, NOTMapping);
    private static void NOTMapping(ReadOnlySpan<LogicState> Inputs, Span<LogicState> Outputs)
    {
        LogicState input = Inputs[0];
        
        switch (input)
        {
            case LogicState.Low:
            {
                Outputs[0] = LogicState.High;
                return;
            }
            case LogicState.High:
            {
                Outputs[0] = LogicState.Low;
                return;
            }
            case LogicState.HighImpedance:
            {
                Outputs[0] = LogicState.HighImpedance;
                return;
            }
            default:
            {
                // Unreachable code, but added for completeness
                throw new ArgumentOutOfRangeException(nameof(Inputs), "Invalid input logic state.");
            }
        }
    }
}

}