namespace DigitalLogicConcepts;

using System;

using ECSComponents;

internal static class LogicFunctions
{
    #region Definitions

    public static readonly ComponentLogic BUFFER = new ComponentLogic("BUFFER", 1, 1, 1, BUFFERMapping);
    public static readonly ComponentLogic NOT = new ComponentLogic("NOT", 1, 1, 1, NOTMapping);
    public static readonly ComponentLogic AND = new ComponentLogic("AND", 2, int.MaxValue, 1, ANDMapping);
    public static readonly ComponentLogic OR = new ComponentLogic("OR", 2, int.MaxValue, 1, ORMapping);
    public static readonly ComponentLogic XOR = new ComponentLogic("XOR", 2, int.MaxValue, 1, XORMapping);
    public static readonly ComponentLogic NAND = new ComponentLogic("NAND", 2, int.MaxValue, 1, NANDMapping);
    public static readonly ComponentLogic NOR = new ComponentLogic("NOR", 2, int.MaxValue, 1, NORMapping);
    public static readonly ComponentLogic XNOR = new ComponentLogic("XNOR", 2, int.MaxValue, 1, XNORMapping);

    #endregion

    #region Mappings

    private static void BUFFERMapping(ReadOnlySpan<LogicState> Inputs, Span<LogicState> Outputs)
    {
        LogicState input = Inputs[0];
        
        switch (input)
        {
            case LogicState.Low:
            {
                Outputs[0] = LogicState.Low;
                return;
            }
            case LogicState.High:
            {
                Outputs[0] = LogicState.High;
                return;
            }
            case LogicState.HighImpedance:
            {
                Outputs[0] = LogicState.Unknown;
                return;
            }
            case LogicState.Unknown:
            {
                Outputs[0] = LogicState.Unknown;
                return;
            }
        }
    }

    private static void ANDMapping(ReadOnlySpan<LogicState> Inputs, Span<LogicState> Outputs)
    {
        bool hasUndefined = false;

        foreach (LogicState input in Inputs)
        {
            switch (input)
            {
                case LogicState.Low:
                {
                    Outputs[0] = LogicState.Low;
                    return;
                }
                case LogicState.HighImpedance:
                {
                    hasUndefined = true;
                    continue;
                }
                case LogicState.Unknown:
                {
                    hasUndefined = true;
                    continue;
                }
            }
        }

        Outputs[0] = hasUndefined ? LogicState.Unknown : LogicState.High;
        return;
    }

    private static void ORMapping(ReadOnlySpan<LogicState> Inputs, Span<LogicState> Outputs)
    {
        bool hasUndefined = false;

        foreach (LogicState input in Inputs)
        {
            switch (input)
            {
                case LogicState.High:
                {
                    Outputs[0] = LogicState.High;
                    return;
                }
                case LogicState.HighImpedance:
                {
                    hasUndefined = true;
                    continue;
                }
                case LogicState.Unknown:
                {
                    hasUndefined = true;
                    continue;
                }
            }
        }

        Outputs[0] = hasUndefined ? LogicState.Unknown : LogicState.Low;
        return;
    }

    private static void XORMapping(ReadOnlySpan<LogicState> Inputs, Span<LogicState> Outputs)
    {
        int highCount = 0;

        foreach (LogicState input in Inputs)
        {
            switch (input)
            {
                case LogicState.High:
                {
                    highCount++;
                    continue;
                }
                case LogicState.HighImpedance:
                {
                    Outputs[0] = LogicState.Unknown;
                    return;
                }
                case LogicState.Unknown:
                {
                    Outputs[0] = LogicState.Unknown;
                    return;
                }
            }
        }

        Outputs[0] = (highCount % 2 == 1) ? LogicState.High : LogicState.Low;
        return;
    }

    private static void NANDMapping(ReadOnlySpan<LogicState> Inputs, Span<LogicState> Outputs)
    {
        bool hasUndefined = false;

        foreach (LogicState input in Inputs)
        {
            switch (input)
            {
                case LogicState.Low:
                {
                    Outputs[0] = LogicState.High;
                    return;
                }
                case LogicState.HighImpedance:
                {
                    hasUndefined = true;
                    continue;
                }
                case LogicState.Unknown:
                {
                    hasUndefined = true;
                    continue;
                }
            }
        }

        Outputs[0] = hasUndefined ? LogicState.Unknown : LogicState.Low;
        return;
    }

    private static void NORMapping(ReadOnlySpan<LogicState> Inputs, Span<LogicState> Outputs)
    {
        bool hasUndefined = false;

        foreach (LogicState input in Inputs)
        {
            switch (input)
            {
                case LogicState.High:
                {
                    Outputs[0] = LogicState.Low;
                    return;
                }
                case LogicState.HighImpedance:
                {
                    hasUndefined = true;
                    continue;
                }
                case LogicState.Unknown:
                {
                    hasUndefined = true;
                    continue;
                }
            }
        }

        Outputs[0] = hasUndefined ? LogicState.Unknown : LogicState.High;
        return;
    }

    private static void XNORMapping(ReadOnlySpan<LogicState> Inputs, Span<LogicState> Outputs)
    {
        int highCount = 0;

        foreach (LogicState input in Inputs)
        {
            switch (input)
            {
                case LogicState.High:
                {
                    highCount++;
                    continue;
                }
                case LogicState.HighImpedance:
                {
                    Outputs[0] = LogicState.Unknown;
                    return;
                }
                case LogicState.Unknown:
                {
                    Outputs[0] = LogicState.Unknown;
                    return;
                }
            }
        }

        Outputs[0] = (highCount % 2 == 1) ? LogicState.Low : LogicState.High;
        return;
    }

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
                Outputs[0] = LogicState.Unknown;
                return;
            }
            case LogicState.Unknown:
            {
                Outputs[0] = LogicState.Unknown;
                return;
            }
        }
    }

    #endregion
}