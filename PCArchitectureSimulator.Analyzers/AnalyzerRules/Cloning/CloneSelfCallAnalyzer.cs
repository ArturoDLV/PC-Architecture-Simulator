namespace PCArchitectureSimulator.Analyzers;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class CloneSelfCallAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "PCAS0001";

    private static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor
    (
        DiagnosticId,
        "CloneSelf call outside CloneContext",
        "IDeepCloneable<T>.CloneSelf must only be called by CloneContext",
        "Cloning",
        DiagnosticSeverity.Error,
        isEnabledByDefault: true
    );

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext Context)
    {
        Context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        Context.EnableConcurrentExecution();

        Context.RegisterCompilationStartAction
        (
            startContext =>
            {
                INamedTypeSymbol? cloneableType = startContext.Compilation.GetTypeByMetadataName("Helpers.IDeepCloneable`1");
                INamedTypeSymbol? cloneContextType = startContext.Compilation.GetTypeByMetadataName("Helpers.CloneContext");

                if ((cloneableType == null) || (cloneContextType == null))
                {
                    return;
                }

                startContext.RegisterOperationAction
                (
                    operationContext =>
                    {
                        IInvocationOperation invocation = (IInvocationOperation)operationContext.Operation;

                        if (CloneAnalyzerUtilities.ImplementsCloneSelf(invocation.TargetMethod, cloneableType) == false)
                        {
                            return;
                        }

                        INamedTypeSymbol callerType = operationContext.ContainingSymbol.ContainingType;

                        if (SymbolEqualityComparer.Default.Equals(callerType, cloneContextType) == false)
                        {
                            operationContext.ReportDiagnostic(Diagnostic.Create(Rule, invocation.Syntax.GetLocation()));
                        }
                    },

                    OperationKind.Invocation
                );
            }
        );
    }
}