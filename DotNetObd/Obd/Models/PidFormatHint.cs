namespace DotNetObd.Obd.Models;

/// <summary>
/// UI-oriented formatting hints for rendering PID values.
/// </summary>
public enum PidFormatHint
{
    /// <summary>Fallback formatting when no specific hint exists.</summary>
    Default,

    /// <summary>Render as rounded whole number.</summary>
    Integer,

    /// <summary>Render with one fractional digit.</summary>
    OneDecimal,

    /// <summary>Render with two fractional digits.</summary>
    TwoDecimals,

    /// <summary>Render as percentage text.</summary>
    Percent
}
