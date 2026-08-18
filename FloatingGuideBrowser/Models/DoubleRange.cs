namespace FloatingGuideBrowser.Models;

public readonly record struct DoubleRange(double Min, double Max, double Default)
{
    public bool Contains(double value) => double.IsFinite(value) && value >= Min && value <= Max;

    public double Normalize(double value) => Contains(value) ? value : Default;
}
