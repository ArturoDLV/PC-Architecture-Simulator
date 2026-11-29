using System;

namespace DigitalLogicConcepts
{

internal delegate void LogicMapping(ReadOnlySpan<LogicState> Inputs, Span<LogicState> Outputs);

}