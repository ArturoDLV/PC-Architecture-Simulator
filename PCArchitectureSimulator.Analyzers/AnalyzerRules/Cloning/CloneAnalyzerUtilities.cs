namespace PCArchitectureSimulator.Analyzers;

using Microsoft.CodeAnalysis;

internal static class CloneAnalyzerUtilities
{
    public static bool ImplementsCloneSelf(IMethodSymbol Method, INamedTypeSymbol CloneableType)
    {
        if (Method.Name != "CloneSelf")
        {
            return false;
        }

        INamedTypeSymbol containingType = Method.ContainingType;

        if (SymbolEqualityComparer.Default.Equals(containingType.OriginalDefinition, CloneableType))
        {
            return true;
        }

        foreach (INamedTypeSymbol interfaceType in containingType.AllInterfaces)
        {
            if (!SymbolEqualityComparer.Default.Equals(interfaceType.OriginalDefinition, CloneableType))
            {
                continue;
            }

            foreach (ISymbol member in interfaceType.GetMembers("CloneSelf"))
            {
                IMethodSymbol? implementation = containingType.FindImplementationForInterfaceMember(member) as IMethodSymbol;

                if ((implementation != null) &&
                (SymbolEqualityComparer.Default.Equals(implementation.OriginalDefinition, Method.OriginalDefinition) == true))
                {
                    return true;
                }
            }
        }

        return false;
    }
}