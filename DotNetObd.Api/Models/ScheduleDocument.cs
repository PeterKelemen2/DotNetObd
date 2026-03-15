namespace DotNetObd.Api.Models;

public class ScheduleDocument
{
    public List<GroupEntry> Groups { get; set; } = [];
    public List<TriggerEntry> Triggers { get; set; } = [];
}

public class GroupEntry
{
    public int IntervalMs { get; set; }
    public List<string> Pids { get; set; } = [];
}

public class TriggerEntry
{
    public string WatchedPid { get; set; } = "";
    public double DeltaThreshold { get; set; }
    public string Direction { get; set; } = "Any";
    public int DurationMs { get; set; }
    public List<string> AffectedPids { get; set; } = [];
}

