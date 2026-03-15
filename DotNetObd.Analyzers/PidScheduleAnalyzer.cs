using System.Collections.Immutable;
using DotNetObd.Analyzers.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace DotNetObd.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PidScheduleAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(
            Diagnostics.MissingDependency,
            Diagnostics.UnscheduledAffectedPid,
            Diagnostics.RedundantTriggerDirection);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(Analyze, SyntaxKind.InvocationExpression);
    }

    // ── Entry point ───────────────────────────────────────────────────────────

    private static void Analyze(SyntaxNodeAnalysisContext ctx)
    {
        var invocation = (InvocationExpressionSyntax)ctx.Node;

        // Only care about AddGroup / AddTrigger calls
        if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess) return;
        var methodName = memberAccess.Name.Identifier.Text;
        if (methodName is not ("AddGroup" or "AddTrigger")) return;

        // Only process the leaf to avoid re-analysing the same chain O(n) times
        if (!ChainExtractor.IsChainLeaf(invocation)) return;

        // Confirm the receiver is a PidSchedule (guards against other types with same method names)
        var receiverType = ctx.SemanticModel.GetTypeInfo(memberAccess.Expression).Type;
        if (receiverType?.Name != "PidSchedule") return;

        // ── Collect the full chain ────────────────────────────────────────────
        var chain = ChainExtractor.ExtractChain(invocation);

        var addGroupCalls  = chain.Where(c => ChainExtractor.GetMethodName(c) == "AddGroup").ToList();
        var addTriggerCalls = chain.Where(c => ChainExtractor.GetMethodName(c) == "AddTrigger").ToList();

        // ── Build a set of all registered PID codes ───────────────────────────
        var registeredCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var call in addGroupCalls)
        {
            // AddGroup(intervalMs, pid1, pid2, ...) — skip the first arg (interval)
            foreach (var arg in call.ArgumentList.Arguments.Skip(1))
            {
                var info = PidCodeResolver.Resolve(arg.Expression, ctx.SemanticModel);
                if (info is not null) registeredCodes.Add(info.PidCode);
            }
        }

        // ── DOBD001: Missing CalculatedPid dependency ─────────────────────────
        foreach (var call in addGroupCalls)
        {
            foreach (var arg in call.ArgumentList.Arguments.Skip(1))
            {
                var info = PidCodeResolver.Resolve(arg.Expression, ctx.SemanticModel);
                if (info is null || !info.IsCalculated) continue;

                foreach (var dep in info.DependencyPids)
                {
                    if (!registeredCodes.Contains(dep))
                    {
                        ctx.ReportDiagnostic(Diagnostic.Create(
                            Diagnostics.MissingDependency,
                            arg.GetLocation(),
                            arg.Expression.ToString(), // e.g. "CalculatedPids.FuelFlowPid"
                            dep));
                    }
                }
            }
        }

        // ── DOBD002 + DOBD003: Trigger checks ────────────────────────────────
        if (addTriggerCalls.Count == 0) return;

        // ── DOBD003: collect per-watched-PID trigger entries ──────────────────
        // key: watchedPidCode → list of (directionText, watchedArgLocation)
        var watchedPidTriggers = new Dictionary<string, List<(string Direction, Location Location)>>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var call in addTriggerCalls)
        {
            var args = call.ArgumentList.Arguments;
            if (args.Count == 0) continue;

            // ── DOBD002: affected PID not registered in any AddGroup ──────────
            int affectedStart = GetAffectedPidsStartIndex(args, ctx.SemanticModel);
            for (int i = affectedStart; i < args.Count; i++)
            {
                var info = PidCodeResolver.Resolve(args[i].Expression, ctx.SemanticModel);
                if (info is null) continue;

                if (!registeredCodes.Contains(info.PidCode))
                {
                    ctx.ReportDiagnostic(Diagnostic.Create(
                        Diagnostics.UnscheduledAffectedPid,
                        args[i].GetLocation(),
                        args[i].Expression.ToString()));
                }
            }

            // ── DOBD003 data collection ───────────────────────────────────────
            var watchedInfo = PidCodeResolver.Resolve(args[0].Expression, ctx.SemanticModel);
            if (watchedInfo is null) continue;

            var direction = GetDirectionText(args, ctx.SemanticModel); // "Increase", "Decrease", or "Any"

            if (!watchedPidTriggers.TryGetValue(watchedInfo.PidCode, out var list))
                watchedPidTriggers[watchedInfo.PidCode] = list = new List<(string, Location)>();

            list.Add((direction, args[0].GetLocation()));
        }

        // Emit DOBD003 for each watched PID that has overlapping triggers
        foreach (var kvp in watchedPidTriggers)
        {
            var triggers = kvp.Value;
            if (triggers.Count <= 1) continue;

            var locationsToWarn = new List<Location>();

            bool hasAny = triggers.Any(t => t.Direction == "Any");
            if (hasAny)
            {
                // Any + anything else = full overlap: warn every trigger in the group
                if (triggers.Count > 1)
                    foreach (var t in triggers) locationsToWarn.Add(t.Location);
            }
            else
            {
                // No Any: warn only pairs that share the exact same specific direction
                var byDirection = new Dictionary<string, List<Location>>(StringComparer.Ordinal);
                foreach (var t in triggers)
                {
                    if (!byDirection.TryGetValue(t.Direction, out var locs))
                        byDirection[t.Direction] = locs = new List<Location>();
                    locs.Add(t.Location);
                }
                foreach (var dg in byDirection.Values)
                    if (dg.Count > 1)
                        locationsToWarn.AddRange(dg);
            }

            if (locationsToWarn.Count == 0) continue;

            var watchedDisplay = ResolveDisplayName(kvp.Key, addGroupCalls, ctx.SemanticModel)
                                 ?? kvp.Key;

            // Build a direction summary for the message, e.g. "Increase, Any" or "Increase x2"
            var directionSummary = BuildDirectionSummary(triggers);

            foreach (var loc in locationsToWarn)
            {
                ctx.ReportDiagnostic(Diagnostic.Create(
                    Diagnostics.RedundantTriggerDirection,
                    loc,
                    watchedDisplay,
                    directionSummary));
            }
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Returns a canonical direction string for an AddTrigger argument list.
    /// Returns the member name ("Increase", "Decrease", or "Any") — no "DeltaDirection." prefix.
    /// </summary>
    private static string GetDirectionText(
        SeparatedSyntaxList<ArgumentSyntax> args,
        SemanticModel model)
    {
        if (args.Count >= 3)
        {
            var typeInfo = model.GetTypeInfo(args[2].Expression).Type;
            if (typeInfo?.Name == "DeltaDirection")
            {
                // Strip the "DeltaDirection." qualifier for readability
                var text = args[2].Expression.ToString();
                var dot = text.LastIndexOf('.');
                return dot >= 0 ? text.Substring(dot + 1) : text;
            }
        }
        return "Any"; // default when the direction overload is not used
    }

    /// <summary>
    /// Builds a human-readable summary of directions for the DOBD003 message.
    /// e.g. "Increase, Any"  or  "Increase x2"
    /// </summary>
    private static string BuildDirectionSummary(List<(string Direction, Location Location)> triggers)
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var t in triggers)
            counts[t.Direction] = counts.TryGetValue(t.Direction, out var c) ? c + 1 : 1;

        var parts = new List<string>();
        foreach (var kvp in counts)
            parts.Add(kvp.Value > 1 ? $"{kvp.Key} x{kvp.Value}" : kvp.Key);

        return string.Join(", ", parts);
    }

    /// <summary>
    /// Finds where the params IObdPid[] affected arguments begin in an AddTrigger call.
    /// </summary>
    /// at the first argument whose type implements IObdPid.
    /// Handles both the 3-leading-arg overload (no direction) and the 4-leading-arg overload.
    /// </summary>
    private static int GetAffectedPidsStartIndex(
        SeparatedSyntaxList<ArgumentSyntax> args,
        SemanticModel model)
    {
        for (int i = 1; i < args.Count; i++)
        {
            var type = model.GetTypeInfo(args[i].Expression).Type;
            if (type is not null && ImplementsIObdPid(type))
                return i;
        }
        return args.Count; // no affected PIDs found
    }

    private static bool ImplementsIObdPid(ITypeSymbol type) =>
        type.Name is "ObdPid" or "CalculatedPid" ||
        type.AllInterfaces.Any(i => i.Name is "IObdPid" or "IEcuPid" or "ICalculatedPid");

    /// <summary>
    /// Finds the source expression text for a PID code by looking it up in the AddGroup calls,
    /// for use in a more readable diagnostic message.
    /// </summary>
    private static string? ResolveDisplayName(
        string pidCode,
        List<InvocationExpressionSyntax> addGroupCalls,
        SemanticModel model)
    {
        foreach (var call in addGroupCalls)
        {
            foreach (var arg in call.ArgumentList.Arguments.Skip(1))
            {
                var info = PidCodeResolver.Resolve(arg.Expression, model);
                if (info?.PidCode.Equals(pidCode, StringComparison.OrdinalIgnoreCase) == true)
                    return arg.Expression.ToString();
            }
        }
        return null;
    }
}


