using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace DotNetObd.Analyzers.Helpers;

/// <summary>
/// Walks a PidSchedule fluent call chain to extract all AddGroup and AddTrigger invocations.
/// </summary>
internal static class ChainExtractor
{
    private static readonly HashSet<string> ChainMethodNames =
        new(StringComparer.Ordinal) { "AddGroup", "AddTrigger" };

    /// <summary>
    /// Returns true when this invocation is the leaf (outermost) call in a PidSchedule chain,
    /// i.e. its result is not itself the receiver of another AddGroup / AddTrigger call.
    /// This prevents running the full chain analysis once per call in an n-deep chain.
    /// </summary>
    public static bool IsChainLeaf(InvocationExpressionSyntax invocation)
    {
        // The invocation is NOT the leaf when:
        //   invocation  →  parent: MemberAccessExpression (invocation is the .Expression / receiver)
        //                →  grandparent: InvocationExpression whose method is a chain method
        return !(
            invocation.Parent is MemberAccessExpressionSyntax parentAccess &&
            parentAccess.Expression == invocation &&
            parentAccess.Parent is InvocationExpressionSyntax &&
            ChainMethodNames.Contains(parentAccess.Name.Identifier.Text));
    }

    /// <summary>
    /// Starting from the leaf, walks back through the chain and returns all
    /// AddGroup / AddTrigger invocations in order (outermost-first is index 0).
    /// </summary>
    public static List<InvocationExpressionSyntax> ExtractChain(InvocationExpressionSyntax leaf)
    {
        var result = new List<InvocationExpressionSyntax>();
        ExpressionSyntax current = leaf;

        while (current is InvocationExpressionSyntax inv &&
               inv.Expression is MemberAccessExpressionSyntax memberAccess &&
               ChainMethodNames.Contains(memberAccess.Name.Identifier.Text))
        {
            result.Insert(0, inv);
            current = memberAccess.Expression; // step to the receiver
        }

        return result;
    }

    /// <summary>Returns the method name of an AddGroup / AddTrigger invocation.</summary>
    public static string? GetMethodName(InvocationExpressionSyntax invocation) =>
        invocation.Expression is MemberAccessExpressionSyntax ma
            ? ma.Name.Identifier.Text
            : null;
}

