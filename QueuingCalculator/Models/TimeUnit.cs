namespace QueuingCalculator.Models;

public enum TimeUnit { Seconds, Minutes, Hours }

// Minutes are the canonical internal unit: every input is converted to minutes before calculating.
public static class TimeUnitExtensions
{
    public static double Minutes(this TimeUnit unit) => unit switch
    {
        TimeUnit.Seconds => 1.0 / 60.0,
        TimeUnit.Minutes => 1.0,
        TimeUnit.Hours => 60.0,
        _ => throw new ArgumentOutOfRangeException(nameof(unit))
    };

    public static string Label(this TimeUnit unit) => unit switch
    {
        TimeUnit.Seconds => "sec",
        TimeUnit.Minutes => "min",
        TimeUnit.Hours => "hr",
        _ => ""
    };
}
