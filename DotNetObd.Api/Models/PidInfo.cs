// ReSharper disable NotAccessedPositionalProperty.Global
namespace DotNetObd.Api.Models;

/// <summary>PID metadata exposed to the schedule builder UI.</summary>
public record PidInfo(string Code, string Name, bool IsCalculated, string[] DependencyCodes);

