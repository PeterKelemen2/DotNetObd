using Microsoft.CodeAnalysis;

namespace DotNetObd.Analyzers;

internal static class Diagnostics
{
    private const string Category = "DotNetObd.Schedule";

    /// <summary>
    /// DOBD001: A CalculatedPid is in a group but one of its declared DependencyPids is
    /// not registered in any AddGroup call in the same chain.
    /// </summary>
    public static readonly DiagnosticDescriptor MissingDependency = new(
        id: "DOBD001",
        title: "CalculatedPid dependency not registered in schedule",
        messageFormat: "'{0}' depends on PID '{1}' which is not registered in any AddGroup call",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description:
            "A CalculatedPid reads a sensor value from the cache, but the PID that provides " +
            "that value is not polled in any group. The calculated value will always be null.");

    /// <summary>
    /// DOBD002: An affected PID in an AddTrigger call is not registered in any AddGroup call.
    /// It can never be promoted because the scheduler does not poll it.
    /// </summary>
    public static readonly DiagnosticDescriptor UnscheduledAffectedPid = new(
        id: "DOBD002",
        title: "Trigger affected PID not registered in schedule",
        messageFormat: "'{0}' is listed as an affected PID but is not registered in any AddGroup call and can never be promoted",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description:
            "An affected PID in an AddTrigger call is not polled in any group. " +
            "Promoting it has no effect because the scheduler never queries it.");

    /// <summary>
    /// DOBD003: Two or more AddTrigger calls for the same watched PID have overlapping directions.
    /// Covers exact duplicates (Increase+Increase) and Any+specific (Any subsumes Increase/Decrease).
    /// </summary>
    public static readonly DiagnosticDescriptor RedundantTriggerDirection = new(
        id: "DOBD003",
        title: "Redundant trigger: overlapping watched PID and direction",
        messageFormat: "Triggers for '{0}' have overlapping directions ({1}) and will always fire on the same condition",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description:
            "Two or more AddTrigger calls watch the same PID with directions that overlap. " +
            "'Any' already covers both 'Increase' and 'Decrease', so pairing it with either is redundant. " +
            "Two triggers with the same specific direction are also redundant.");
}



