using System.Reflection;
using DotNetObd.Api.Models;
using DotNetObd.Obd.Interfaces;
using DotNetObd.Obd.Pids;

namespace DotNetObd.Api.Services;

/// <summary>
/// Reflects over <see cref="StandardPids"/> and <see cref="CalculatedPids"/> once at startup
/// to produce a flat, immutable registry of every available PID.
/// </summary>
public class PidRegistry
{
    private readonly IReadOnlyDictionary<string, IObdPid> _byCode;

    public IReadOnlyList<PidInfo> All { get; }

    public PidRegistry()
    {
        var entries = new List<(PidInfo Info, IObdPid Instance)>();

        foreach (var type in new[] { typeof(StandardPids), typeof(CalculatedPids) })
        {
            foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (field.GetValue(null) is not IObdPid pid) continue;

                var isCalc = pid is ICalculatedPid;
                var deps = pid is ICalculatedPid calc
                    ? calc.DependencyPids.ToArray()
                    : Array.Empty<string>();

                entries.Add((new PidInfo(pid.Pid, pid.Name, isCalc, deps), pid));
            }
        }

        All = entries.Select(e => e.Info).ToList().AsReadOnly();
        _byCode = entries.ToDictionary(e => e.Info.Code, e => e.Instance);
    }

    public bool TryGet(string code, out IObdPid pid) => _byCode.TryGetValue(code, out pid!);
}

