using System.Text.Json;
using DotNetObd.Api.Models;
using DotNetObd.Obd.Models;

namespace DotNetObd.Api.Services;

/// <summary>
/// Reads and writes <c>schedule.json</c>, converts it to a live <see cref="PidSchedule"/>,
/// and notifies subscribers when the schedule changes so the background service can hot-swap.
/// </summary>
public class ScheduleStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _filePath;
    private readonly PidRegistry _registry;
    private readonly ILogger<ScheduleStore> _logger;

    private ScheduleDocument _current;

    public event Action? Changed;

    public ScheduleDocument Current => _current;

    public ScheduleStore(PidRegistry registry, ILogger<ScheduleStore> logger, IWebHostEnvironment env)
    {
        _registry = registry;
        _logger = logger;
        _filePath = Path.Combine(env.ContentRootPath, "schedule.json");
        _current = Load();
    }

    public void Save(ScheduleDocument document)
    {
        File.WriteAllText(_filePath, JsonSerializer.Serialize(document, JsonOptions));
        _current = document;
        _logger.LogInformation("Schedule saved ({Groups} groups, {Triggers} triggers).",
            document.Groups.Count, document.Triggers.Count);
        Changed?.Invoke();
    }

    /// <summary>
    /// Converts the current <see cref="ScheduleDocument"/> into a runnable <see cref="PidSchedule"/>.
    /// Returns an empty schedule (no groups) if the document has no groups or the file is absent.
    /// </summary>
    public PidSchedule BuildPidSchedule()
    {
        var schedule = new PidSchedule();

        foreach (var group in _current.Groups)
        {
            if (group.IntervalMs <= 0) continue;

            var pids = group.Pids
                .Where(c => _registry.TryGet(c, out _))
                .Select(c => { _registry.TryGet(c, out var p); return p; })
                .ToArray();

            if (pids.Length > 0)
                schedule.AddGroup(group.IntervalMs, pids);
        }

        foreach (var trigger in _current.Triggers)
        {
            if (!_registry.TryGet(trigger.WatchedPid, out var watchedPid)) continue;
            if (!Enum.TryParse<DeltaDirection>(trigger.Direction, ignoreCase: true, out var direction)) continue;
            if (trigger.DeltaThreshold <= 0 || trigger.DurationMs <= 0) continue;

            var affected = trigger.AffectedPids
                .Where(c => _registry.TryGet(c, out _))
                .Select(c => { _registry.TryGet(c, out var p); return p; })
                .ToArray();

            if (affected.Length > 0)
                schedule.AddTrigger(watchedPid, trigger.DeltaThreshold, direction, trigger.DurationMs, affected);
        }

        return schedule;
    }

    private ScheduleDocument Load()
    {
        if (!File.Exists(_filePath))
        {
            _logger.LogInformation("No schedule.json found — starting idle. Configure a schedule at /Schedule.");
            return new ScheduleDocument();
        }

        try
        {
            var json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<ScheduleDocument>(json, JsonOptions)
                   ?? new ScheduleDocument();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load schedule.json — starting idle.");
            return new ScheduleDocument();
        }
    }
}

