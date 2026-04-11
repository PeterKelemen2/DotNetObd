using System.Reflection;
using DotNetObd.Api.Models;
using DotNetObd.Obd.Interfaces;

namespace DotNetObd.Api.Services;

/// <summary>
/// Scans every public static field across all types in the DotNetObd assembly once at startup
/// to produce a flat, immutable registry of every available PID.
/// New PID classes added to the library are picked up automatically without changing this class.
/// </summary>
public class PidRegistry
{
    private readonly IReadOnlyDictionary<string, IObdPid> _byCode;

    public IReadOnlyList<PidInfo> All { get; }

    public PidRegistry()
    {
        // Discover every type in the DotNetObd core assembly
        var obdAssembly = typeof(IObdPid).Assembly;

        var entries = new List<(PidInfo Info, IObdPid Instance)>();

        foreach (var type in obdAssembly.GetExportedTypes())
        {
            foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (!typeof(IObdPid).IsAssignableFrom(field.FieldType)) continue;
                if (field.GetValue(null) is not IObdPid pid) continue;

                // Skip duplicates (e.g. the same instance exposed from multiple types)
                if (entries.Any(e => e.Info.Code == pid.Pid)) continue;

                var isCalc = pid is ICalculatedPid;
                var deps = pid is ICalculatedPid calc
                    ? calc.DependencyPids.ToArray()
                    : Array.Empty<string>();

                entries.Add((new PidInfo(pid.Pid, pid.Name, pid.Unit, pid.FormatHint, isCalc, deps), pid));
            }
        }

        All = entries.Select(e => e.Info).ToList().AsReadOnly();
        _byCode = entries.ToDictionary(e => e.Info.Code, e => e.Instance);
    }

    public bool TryGet(string code, out IObdPid pid) => _byCode.TryGetValue(code, out pid!);
}
