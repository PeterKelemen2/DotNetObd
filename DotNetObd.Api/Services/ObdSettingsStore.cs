using System.Text.Json;
using DotNetObd.Api.Configuration;
using Microsoft.Extensions.Options;

namespace DotNetObd.Api.Services;

/// <summary>
/// Persists adapter settings (serial port, baud rate) to <c>obd-settings.json</c>,
/// seeding from <see cref="ObdOptions"/> defaults on first run.
/// Raises <see cref="Changed"/> whenever settings are saved so the background service
/// can reconnect immediately with the new values.
/// </summary>
public class ObdSettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _filePath;
    private readonly ILogger<ObdSettingsStore> _logger;

    private ObdSettings _current;

    public event Action? Changed;

    public ObdSettings Current => _current;

    public ObdSettingsStore(IOptions<ObdOptions> defaults, ILogger<ObdSettingsStore> logger, IWebHostEnvironment env)
    {
        _logger = logger;
        _filePath = Path.Combine(env.ContentRootPath, "obd-settings.json");
        _current = Load(defaults.Value);
    }

    public void Save(string serialPort, int baudRate)
    {
        var settings = new ObdSettings(serialPort, baudRate);
        File.WriteAllText(_filePath, JsonSerializer.Serialize(settings, JsonOptions));
        _current = settings;
        _logger.LogInformation("OBD settings saved: Port={Port}, BaudRate={BaudRate}.", serialPort, baudRate);
        Changed?.Invoke();
    }

    private ObdSettings Load(ObdOptions defaults)
    {
        if (!File.Exists(_filePath))
            return new ObdSettings(defaults.SerialPort, defaults.BaudRate);

        try
        {
            var json = File.ReadAllText(_filePath);
            return JsonSerializer.Deserialize<ObdSettings>(json, JsonOptions)
                   ?? new ObdSettings(defaults.SerialPort, defaults.BaudRate);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load obd-settings.json; using defaults.");
            return new ObdSettings(defaults.SerialPort, defaults.BaudRate);
        }
    }
}

public record ObdSettings(string SerialPort, int BaudRate);

