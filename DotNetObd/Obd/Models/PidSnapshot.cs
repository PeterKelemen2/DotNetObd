namespace DotNetObd.Obd.Models;

public class PidSnapshot
{
    public long TimestampMs { get; set; }
    public Dictionary<string, double?> Values { get; set; } = new();

    /// <summary>
    /// Prints all PIDs in the snapshot dynamically.
    /// </summary>
    public void PrintSnapshot()
    {
        var line = $"{TimestampMs,8}ms |";

        foreach (var kvp in Values)
        {
            string formatted = kvp.Value.HasValue 
                ? kvp.Value.Value.ToString("0.00")
                : "NA";

            line += $" {formatted,6} |";
        }

        Console.WriteLine(line);
    }

    /// <summary>
    /// Prints a header line matching the current snapshot keys.
    /// </summary>
    public void PrintHeader()
    {
        var line = $"{"Time",8} |";

        foreach (var kvp in Values)
        {
            line += $" {kvp.Key,6} |";
        }

        Console.WriteLine(line);
    }
}