using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using DotNetObd.Api.Models;

namespace DotNetObd.Api.Services;

/// <summary>
/// Persists simulation configuration to <c>simulation.json</c> and the test-mode
/// enabled flag to <c>appsettings.json</c> so it survives restarts.
/// Raises <see cref="Changed"/> on any state change so both the simulator and the
/// real background service can react immediately.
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

    private SimulationDocument _current;
    private bool _testModeEnabled;

    public event Action? Changed;

    public bool IsTestModeEnabled => _testModeEnabled;
    public SimulationDocument Current => _current;

    public SimulationStore(ILogger<SimulationStore> logger, IWebHostEnvironment env, IConfiguration configuration)
    {
        _logger = logger;
        _simFilePath = Path.Combine(env.ContentRootPath, "simulation.json");
        _appSettingsPath = Path.Combine(env.ContentRootPath, "appsettings.json");
        _current = LoadSimulation();
        _testModeEnabled = configuration.GetValue<bool>("Simulation:TestModeEnabled");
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
        File.WriteAllText(_simFilePath, JsonSerializer.Serialize(document, JsonOptions));
        _current = document;
        _logger.LogInformation("Simulation config saved ({PidCount} PID entries).", document.Pids.Count);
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

