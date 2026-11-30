namespace ECSComponents;

using System;

using Helpers;

internal readonly record struct ComponentDelay : IComponent<ComponentDelay>
{
    public readonly ulong Delay;
    public readonly double UpperToleranceBounding;
    public readonly double LowerToleranceBounding;

    public ComponentDelay(ulong Delay)
    {
        if (Delay == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(Delay), "Delay cannot be 0.");
        }

        this.Delay = Delay;
        UpperToleranceBounding = Delay + 1;
        LowerToleranceBounding = Delay - 1;
    }

    public ComponentDelay(ulong Delay, double UpperToleranceBounding, double LowerToleranceBounding)
    {
        if (Delay == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(Delay), "Delay cannot be 0.");
        }

        if ((double.IsFinite(UpperToleranceBounding) == false) || double.IsNegative(UpperToleranceBounding) == true)
        {
            throw new ArgumentOutOfRangeException(nameof(UpperToleranceBounding), "The upper tolerance bound has to be a non-negative number.");
        }

        if ((double.IsFinite(LowerToleranceBounding) == false) || double.IsNegative(LowerToleranceBounding) == true)
        {
            throw new ArgumentOutOfRangeException(nameof(LowerToleranceBounding), "The lower tolerance bound has to be a non-negative number.");
        }

        double doubleDelay = (double)Delay;
        if (((LowerToleranceBounding <= doubleDelay) && (doubleDelay <= UpperToleranceBounding)) == false)
        {
            throw new ArgumentException("Invalid ordering of arguments. Delay must be between the lower and upper tolerance bounds (inclusive).");
        }

        this.Delay = Delay;
        this.UpperToleranceBounding = UpperToleranceBounding;
        this.LowerToleranceBounding = LowerToleranceBounding;
    }

    public ComponentDelay CloneSelf(CloneContext context)
    {
        return this;
    }
}