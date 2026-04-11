using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using DotNetObd.Api.Configuration;
using DotNetObd.Api.Models;
using Microsoft.Extensions.Options;

namespace DotNetObd.Api.Services;

/// <summary>
/// Persists simulation configuration to <c>simulation.json</c> and the test-mode
/// enabled flag to <c>appsettings.json</c> so it survives restarts.
/// The in-memory/current document is normalized to always include all PIDs
/// currently present in <see cref="PidRegistry"/>.
/// </summary>
public class SimulationStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _simFilePath;
    private readonly string _appSettingsPath;
    private readonly ILogger<SimulationStore> _logger;
    private readonly PidRegistry _registry;
    private readonly SimulationOptions _options;

    private SimulationDocument _current;
    private bool _testModeEnabled;

    public event Action? Changed;

    public bool IsTestModeEnabled => _testModeEnabled;
    public SimulationDocument Current => _current;

    public SimulationStore(
        ILogger<SimulationStore> logger,
        IWebHostEnvironment env,
        IOptions<SimulationOptions> simulationOptions,
        PidRegistry registry)
    {
        _logger = logger;
        _registry = registry;
        _options = simulationOptions.Value;
        _simFilePath = Path.Combine(env.ContentRootPath, "simulation.json");
        _appSettingsPath = Path.Combine(env.ContentRootPath, "appsettings.json");

        _current = NormalizeDocument(LoadSimulation());
        _testModeEnabled = _options.TestModeEnabled;

        // Keep disk state in sync with normalized full-PID view for editing/UI use.
        PersistSimulation(_current);
    }

    public void SetTestModeEnabled(bool enabled)
    {
        _testModeEnabled = enabled;
        PersistTestModeToAppSettings(enabled);
        _logger.LogInformation("Test mode {State}.", enabled ? "enabled" : "disabled");
        Changed?.Invoke();
    }

    public void Save(SimulationDocument document)
    {
        var normalized = NormalizeDocument(document);
        PersistSimulation(normalized);
        _current = normalized;
        _logger.LogInformation("Simulation config saved ({PidCount} PID entries).", normalized.Pids.Count);
        Changed?.Invoke();
    }

    // ── private helpers ───────────────────────────────────────────────────────

    private SimulationDocument LoadSimulation()
    {
        if (!File.Exists(_simFilePath))
            return new SimulationDocument();

        try
        {
            var json = File.ReadAllText(_simFilePath);
            return JsonSerializer.Deserialize<SimulationDocument>(json, JsonOptions)
                   ?? new SimulationDocument();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load simulation.json — using defaults.");
            return new SimulationDocument();
        }
    }

    private SimulationDocument NormalizeDocument(SimulationDocument source)
    {
        var defaultPhases = NormalizeDefaultPhases(source.DefaultPhases);

        var filePids = source.Pids
            .Where(p => !string.IsNullOrWhiteSpace(p.PidCode))
            .GroupBy(p => p.PidCode.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Last(), StringComparer.OrdinalIgnoreCase);

        var optionPids = _options.Pids
            .Where(p => !string.IsNullOrWhiteSpace(p.PidCode))
            .GroupBy(p => p.PidCode.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.Last(), StringComparer.OrdinalIgnoreCase);

        var normalizedPids = new List<SimPidConfig>(_registry.All.Count);

        foreach (var pid in _registry.All.OrderBy(p => p.Code, StringComparer.OrdinalIgnoreCase))
        {
            filePids.TryGetValue(pid.Code, out var fromFile);
            optionPids.TryGetValue(pid.Code, out var fromOptions);

            // Program-level options define range defaults for known PIDs.
            // simulation.json can still override phases for the same PID.
            var effectiveMin = fromOptions is not null
                ? Math.Min(fromOptions.Min, fromOptions.Max)
                : fromFile is not null
                    ? Math.Min(fromFile.Min, fromFile.Max)
                    : Math.Min(_options.DefaultMinValue, _options.DefaultMaxValue);

            var effectiveMax = fromOptions is not null
                ? Math.Max(fromOptions.Min, fromOptions.Max)
                : fromFile is not null
                    ? Math.Max(fromFile.Min, fromFile.Max)
                    : Math.Max(_options.DefaultMinValue, _options.DefaultMaxValue);

            normalizedPids.Add(new SimPidConfig
            {
                PidCode = pid.Code,
                Min = effectiveMin,
                Max = effectiveMax,
                Phases = NormalizeOptionalPhases(fromFile?.Phases)
            });
        }

        return new SimulationDocument
        {
            DefaultPhases = defaultPhases,
            Pids = normalizedPids
        };
    }

    private static List<SimPhase> NormalizeDefaultPhases(List<SimPhase>? phases)
    {
        var normalized = NormalizeOptionalPhases(phases);
        return normalized ??
        [
            new SimPhase { Direction = SimDirection.Up, Ticks = 8 },
            new SimPhase { Direction = SimDirection.Flat, Ticks = 3 },
            new SimPhase { Direction = SimDirection.Down, Ticks = 8 },
        ];
    }

    private static List<SimPhase>? NormalizeOptionalPhases(List<SimPhase>? phases)
    {
        if (phases is null) return null;

        var normalized = phases
            .Where(p => p.Ticks > 0)
            .Select(p => new SimPhase { Direction = p.Direction, Ticks = p.Ticks })
            .ToList();

        return normalized.Count > 0 ? normalized : null;
    }

    private void PersistSimulation(SimulationDocument document)
        => File.WriteAllText(_simFilePath, JsonSerializer.Serialize(document, JsonOptions));

    private void PersistTestModeToAppSettings(bool enabled)
    {
        if (!File.Exists(_appSettingsPath))
        {
            _logger.LogWarning("appsettings.json not found; cannot persist TestModeEnabled.");
            return;
        }

        try
        {
            var text = File.ReadAllText(_appSettingsPath);
            var root = JsonNode.Parse(text)!;

            root["Simulation"] ??= new JsonObject();
            root["Simulation"]!["TestModeEnabled"] = enabled;

            File.WriteAllText(_appSettingsPath,
                root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to persist TestModeEnabled to appsettings.json.");
        }
    }
}
