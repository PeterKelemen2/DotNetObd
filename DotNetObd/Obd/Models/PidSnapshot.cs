namespace DotNetObd.Obd.Models;


/// <summary>
/// A point-in-time snapshot of all scheduled PID values.
/// </summary>
public class PidSnapshot
{
    /// <summary>Elapsed milliseconds from the <see cref="System.Diagnostics.Stopwatch"/> at the time of the snapshot.</summary>
    public long TimestampMs { get; set; }

    /// <summary>Keyed by PID code. Each entry holds the PID name and its latest value (null if unavailable).</summary>
    public Dictionary<string, (string Name, double? Value)> Values { get; set; } = new();

    private int GetColumnWidth()
    {
        int width = 6; // minimum width

        foreach (var kvp in Values)
        {
            int nameLen = kvp.Value.Name.Length;
            int valueLen = kvp.Value.Value.HasValue 
                ? kvp.Value.Value.Value.ToString("0.00").Length
                : 2; // "NA"
            width = Math.Max(width, Math.Max(nameLen, valueLen));
        }

        return width;
    }

    /// <summary>Prints a header row with PID names to the console.</summary>
    public void PrintHeader()
    {
        int width = GetColumnWidth();

        var line = $"{"  Time",8} |";
        foreach (var kvp in Values)
            line += $" {kvp.Value.Name.PadLeft(width)} |";

        Console.WriteLine(line);
    }

    /// <summary>Prints one data row with the current PID values to the console.</summary>
    public void PrintSnapshot()
    {
        int width = GetColumnWidth();

        var line = $"{TimestampMs,8}ms |";
        foreach (var kvp in Values)
        {
            string formatted = kvp.Value.Value.HasValue
                ? kvp.Value.Value.Value.ToString("0.00")
                : "NA";

            line += $" {formatted.PadLeft(width)} |";
        }

        Console.WriteLine(line);
    }
}