using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace DotNetObd.Analyzers.Helpers;

/// <summary>
/// Resolved metadata for an IObdPid argument expression.
/// </summary>
internal sealed class PidInfo
{
    public string PidCode { get; }
    public bool IsCalculated { get; }
    public IReadOnlyList<string> DependencyPids { get; }

    public PidInfo(string pidCode, bool isCalculated, IReadOnlyList<string> dependencyPids)
    {
        PidCode = pidCode;
        IsCalculated = isCalculated;
        DependencyPids = dependencyPids;
    }
}

/// <summary>
/// Resolves IObdPid argument expressions to their PID code strings and declared dependencies.
///
/// Resolution order:
///   1. <c>[ObdPidInfo]</c> attribute on the field symbol — works for compiled references and NuGet packages.
///   2. Constructor argument syntax in the field initializer — works for in-solution user-defined PIDs.
///
/// Returns <c>null</c> for anything that cannot be statically resolved (local variables, lambdas,
/// cross-assembly symbols without the attribute). No false-positive warnings are emitted.
/// </summary>
internal static class PidCodeResolver
{
    private const string ObdPidInfoAttributeName = "ObdPidInfoAttribute";

    // ── Public entry point ────────────────────────────────────────────────────

    /// <summary>
    /// Resolves a PID argument expression. Returns <c>null</c> if unresolvable.
    /// </summary>
    public static PidInfo? Resolve(ExpressionSyntax expression, SemanticModel model)
    {
        var fieldSymbol = model.GetSymbolInfo(expression).Symbol as IFieldSymbol;
        return fieldSymbol is null ? null : ResolveField(fieldSymbol, model, new HashSet<string>());
    }

    // ── Resolution ────────────────────────────────────────────────────────────

    private static PidInfo? ResolveField(
        IFieldSymbol field,
        SemanticModel model,
        HashSet<string> visited)
    {
        if (!visited.Add(field.ToDisplayString())) return null; // cycle guard

        // Path 1: [ObdPidInfo] attribute — available for compiled references and NuGet packages
        var fromAttr = ResolveFromAttribute(field);
        if (fromAttr is not null) return fromAttr;

        // Path 2: syntax-tree analysis — available for in-solution source
        return ResolveFromSyntax(field, model, visited);
    }

    // ── Path 1: attribute-based ───────────────────────────────────────────────

    private static PidInfo? ResolveFromAttribute(IFieldSymbol field)
    {
        foreach (var attr in field.GetAttributes())
        {
            if (attr.AttributeClass?.Name != ObdPidInfoAttributeName) continue;
            if (attr.ConstructorArguments.Length == 0) continue;

            // ObdPidInfoAttribute(string pidCode, params string[] dependencyPidCodes)
            var pidCodeArg = attr.ConstructorArguments[0];
            if (pidCodeArg.Value is not string pidCode) continue;

            var deps = new List<string>();
            if (attr.ConstructorArguments.Length > 1)
            {
                var depsArg = attr.ConstructorArguments[1];
                // params string[] arrives as an array TypedConstant
                if (!depsArg.Values.IsDefault)
                    foreach (var v in depsArg.Values)
                        if (v.Value is string depCode)
                            deps.Add(depCode);
            }

            bool isCalculated = field.Type.Name == "CalculatedPid" ||
                                 field.Type.AllInterfaces.Any(i => i.Name == "ICalculatedPid");

            return new PidInfo(pidCode, isCalculated, deps);
        }

        return null;
    }

    // ── Path 2: syntax-tree-based (same compilation only) ────────────────────

    private static PidInfo? ResolveFromSyntax(
        IFieldSymbol field,
        SemanticModel model,
        HashSet<string> visited)
    {
        var fieldTypeName = (field.Type as INamedTypeSymbol)?.OriginalDefinition?.Name;
        if (fieldTypeName is null) return null;

        var declarator = field.DeclaringSyntaxReferences
            .FirstOrDefault()?.GetSyntax() as VariableDeclaratorSyntax;

        if (declarator?.Initializer?.Value is not ExpressionSyntax initExpr) return null;

        var argList = GetArgumentList(initExpr);
        if (argList is null) return null;

        var args = argList.Arguments;

        switch (fieldTypeName)
        {
            // ObdPid<T>(mode, pid, name, decoder) — pid is args[1]
            case "ObdPid" when args.Count >= 2:
            {
                var pidCode = GetStringConstant(args[1].Expression, model);
                return pidCode is null ? null
                    : new PidInfo(pidCode, isCalculated: false, dependencyPids: Array.Empty<string>());
            }

            // CalculatedPid<T>(pid, name, decoder, params deps...) — pid is args[0], deps are args[3+]
            case "CalculatedPid" when args.Count >= 1:
            {
                var pidCode = GetStringConstant(args[0].Expression, model);
                if (pidCode is null) return null;

                var deps = new List<string>();
                for (int i = 3; i < args.Count; i++)
                {
                    if (ResolveDependencyExpression(args[i].Expression, model, visited) is string code)
                        deps.Add(code);
                }
                return new PidInfo(pidCode, isCalculated: true, dependencyPids: deps);
            }

            default:
                return null;
        }
    }

    // ── Dependency expression resolution ─────────────────────────────────────

    /// <summary>
    /// Resolves a dependency arg like <c>StandardPids.MassAirFlow.Pid</c> to its PID code string.
    /// </summary>
    private static string? ResolveDependencyExpression(
        ExpressionSyntax expr,
        SemanticModel model,
        HashSet<string> visited)
    {
        // X.Pid — member access ending in the "Pid" property
        if (expr is MemberAccessExpressionSyntax { Name.Identifier.Text: "Pid" } memberAccess)
        {
            var fieldSymbol = model.GetSymbolInfo(memberAccess.Expression).Symbol as IFieldSymbol;
            return fieldSymbol is not null
                ? ResolveField(fieldSymbol, model, visited)?.PidCode
                : null;
        }

        // Fallback: plain string literal
        return GetStringConstant(expr, model);
    }

    // ── Utilities ────────────────────────────────────────────────────────────

    private static ArgumentListSyntax? GetArgumentList(ExpressionSyntax expr) => expr switch
    {
        ObjectCreationExpressionSyntax o         => o.ArgumentList,
        ImplicitObjectCreationExpressionSyntax i => i.ArgumentList,
        _                                        => null
    };

    private static string? GetStringConstant(ExpressionSyntax expr, SemanticModel model)
    {
        var value = model.GetConstantValue(expr);
        return value.HasValue && value.Value is string s ? s : null;
    }
}
