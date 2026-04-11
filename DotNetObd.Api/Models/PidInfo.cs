// ReSharper disable NotAccessedPositionalProperty.Global
using DotNetObd.Obd.Models;

namespace DotNetObd.Api.Models;

/// <summary>PID metadata exposed to frontend clients.</summary>
public record PidInfo(
    string Code,
    string Name,
    string Unit,
    PidFormatHint FormatHint,
    bool IsCalculated,
    string[] DependencyCodes);
