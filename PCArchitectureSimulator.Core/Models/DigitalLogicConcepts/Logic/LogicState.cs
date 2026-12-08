namespace DigitalLogicConcepts;

/// <summary>
/// Represents the possible states of a digital logic signal.
/// </summary>
public enum LogicState
{
    /// <summary>
    /// Represents a low logic level (0).
    /// </summary>
    Low = 0,

    /// <summary>
    /// Represents a high logic level (1).
    /// </summary>
    High = 1,

    /// <summary>
    /// Represents a high-impedance state, often used to represent not connected.
    /// </summary>
    HighImpedance = 2,

    /// <summary>
    /// Represents a state that can be either high or low, but the system cannot guarantee which one it is.
    /// </summary>
    Unknown = 3
}