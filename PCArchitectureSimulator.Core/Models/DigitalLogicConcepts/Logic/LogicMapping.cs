namespace DigitalLogicConcepts;

using System;

internal delegate void LogicMapping(ReadOnlySpan<LogicState> Inputs, Span<LogicState> Outputs);