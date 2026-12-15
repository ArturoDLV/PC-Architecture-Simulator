namespace PublicAPI;

using System;

using Helpers;

/// <summary>
/// Represents a circuit expression with its associated parameters,
/// including internal delay, input capacitance, driver resistance, wire length, and propagation rate.
/// </summary>
public struct CircuitExpression
{
    /// <summary>
    /// The boolean expression representing the circuit. Must be valid.
    /// </summary>
    public string Expression {get;}

    /// <summary>
    /// The internal delay of the circuit's gates in picoseconds.
    /// </summary>
    public uint InternalDelay {get;}

    /// <summary>
    /// The input capacitance of the circuit in picofarads.
    /// </summary>
    public uint InputCapacitance {get;}

    /// <summary>
    /// The driver resistance of the circuit in ohms.
    /// </summary>
    public uint DriverResistance {get;}

    /// <summary>
    /// The length of the wire in the circuit in millimeters.
    /// </summary>
    public double WireLength {get;}

    /// <summary>
    /// The rate at which signals propagate through wires in picoseconds per millimeter.
    /// </summary>
    public double PropagationRate {get;}

    /// <summary>
    /// Initializes a new instance of circuit expression struct with the specified parameters.
    /// </summary>
    /// <param name="Expression">The boolean expression representing the circuit. Must be valid.</param>
    /// <param name="InternalDelay">The internal delay of the circuit's gates in picoseconds.</param>
    /// <param name="InputCapacitance">The input capacitance of the circuit in picofarads.</param>
    /// <param name="DriverResistance">The driver resistance of the circuit in ohms.</param>
    /// <param name="WireLength">The length of the wire in the circuit in millimeters.</param>
    /// <param name="PropagationRate">The rate at which signals propagate through wires in picoseconds per millimeter.</param>
    public CircuitExpression(string Expression, uint InternalDelay, uint InputCapacitance, uint DriverResistance, double WireLength, double PropagationRate)
    {
        if (BinaryParser.IsAlphabet(Expression) == false)
        {
            throw new ArgumentException("Expression must contain only valid characters.", nameof(Expression));
        }

        if (BinaryParser.ValidateSyntax(Expression) != null)
        {
            throw new ArgumentException("Expression has invalid syntax.", nameof(Expression));
        }

        if (InternalDelay == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(InternalDelay), "Internal delay must be greater than 0.");
        }

        if (InputCapacitance == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(InputCapacitance), "Input capacitance must be greater than zero.");
        }

        if (DriverResistance == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(DriverResistance), "Driver resistance must be greater than zero.");
        }

        if (double.IsNaN(WireLength) || double.IsInfinity(WireLength))
        {
            throw new ArgumentException("Wire length must be a valid number.", nameof(WireLength));
        }
        if (WireLength <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(WireLength), "Wire length must be greater than zero.");
        }

        if (double.IsNaN(PropagationRate) || double.IsInfinity(PropagationRate))
        {
            throw new ArgumentException("Propagation rate must be a valid number.", nameof(PropagationRate));
        }
        if (PropagationRate <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(PropagationRate), "Propagation rate must be greater than zero.");
        }

        double propagationDelay = WireLength * PropagationRate;
        if (double.IsFinite(propagationDelay) == false)
        {
            throw new ArgumentException("Computed wire delay must be finite.");
        }

        if (propagationDelay <= 0.5)
        {
            throw new ArgumentException("Wire length is too short for the given propagation rate, this produces a delay shorter than the smallest time unit (1ps).");
        }

        double roundedPropagationDelay = Math.Round(propagationDelay, 0, MidpointRounding.ToEven);
        if (roundedPropagationDelay > uint.MaxValue)
        {
            throw new ArgumentException("Computed wire delay exceeds the supported range.");
        }

        this.Expression = Expression;
        this.InternalDelay = InternalDelay;
        this.InputCapacitance = InputCapacitance;
        this.DriverResistance = DriverResistance;
        this.WireLength = WireLength;
        this.PropagationRate = PropagationRate;
    }
}