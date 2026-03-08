namespace DotNetObd.Obd.Models;


public class PidSnapshot
{
    public long TimestampMs { get; set; }

    // Key: PID code, Value: (Name, Value)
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

    public void PrintHeader()
    {
        int width = GetColumnWidth();

        var line = $"{"  Time",8} |";
        foreach (var kvp in Values)
            line += $" {kvp.Value.Name.PadLeft(width)} |";

        Console.WriteLine(line);
    }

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