using System.Globalization;

namespace SportsUp.Components.StudentUI;

/// <summary>Small display helpers shared by the student pages.</summary>
public static class StudentFormat
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static string Date(DateTime d) => d.ToString("MMM d, yyyy", Inv);
    public static string Time(DateTime d) => d.ToString("hh:mm tt", Inv);
    public static string Stamp(DateTime d) => $"{Date(d)} • {Time(d)}";

    public static string Ordinal(int n) => n switch { 1 => "1st", 2 => "2nd", 3 => "3rd", _ => $"{n}th" };

    public static string SportEmoji(string sport) => sport switch
    {
        var s when s.Contains("Basketball") => "🏀",
        var s when s.Contains("Volleyball") => "🏐",
        var s when s.Contains("Badminton") => "🏸",
        var s when s.Contains("Table Tennis") => "🏓",
        var s when s.Contains("Athletics") => "🏃",
        var s when s.Contains("Mobile Legends") => "🎮",
        var s when s.Contains("Call of Duty") => "🎯",
        _ => "🏅"
    };

    /// <summary>Name of the Icon component glyph that represents a sport.</summary>
    public static string SportIcon(string sport) => sport switch
    {
        var s when s.Contains("Badminton") || s.Contains("Table Tennis") => "racket",
        var s when s.Contains("Mobile Legends") || s.Contains("Call of Duty") => "gamepad",
        var s when s.Contains("Athletics") => "award",
        _ => "ball"
    };
}
