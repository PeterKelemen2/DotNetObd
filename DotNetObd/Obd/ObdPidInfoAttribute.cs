namespace DotNetObd.Obd;

/// <summary>
/// Encodes PID metadata on a static field so the DotNetObd Roslyn analyzer can read it
/// from compiled metadata (i.e. when the library is consumed as a NuGet package or project reference).
/// </summary>
/// <remarks>
/// Apply to every <c>ObdPid&lt;T&gt;</c> and <c>CalculatedPid&lt;T&gt;</c> static field:
/// <code>
/// [ObdPidInfo("0C")]                         // ECU PID — just the code
/// public static readonly ObdPid&lt;float&gt; EngineRpm = ...;
///
/// [ObdPidInfo("FuelFlow", "10")]             // Calculated — code then direct dependency codes
/// public static readonly CalculatedPid&lt;double&gt; FuelFlowPid = ...;
/// </code>
/// </remarks>
[AttributeUsage(AttributeTargets.Field)]
public sealed class ObdPidInfoAttribute : Attribute
{
    /// <summary>The PID code used as the sensor-cache key for this field.</summary>
    public string PidCode { get; }

    /// <summary>
    /// Direct dependency PID codes for a <c>CalculatedPid</c>.
    /// May include codes of other <c>CalculatedPid</c> fields; the analyzer resolves transitively.
    /// Empty for <c>ObdPid</c> fields.
    /// </summary>
    public string[] DependencyPidCodes { get; }

    /// <param name="pidCode">The PID code for this field.</param>
    /// <param name="dependencyPidCodes">Direct dependency PID codes (for CalculatedPid fields).</param>
    public ObdPidInfoAttribute(string pidCode, params string[] dependencyPidCodes)
    {
        PidCode = pidCode;
        DependencyPidCodes = dependencyPidCodes;
    }
}

