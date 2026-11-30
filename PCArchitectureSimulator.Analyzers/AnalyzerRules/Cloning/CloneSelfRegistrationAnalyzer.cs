namespace PCArchitectureSimulator.Analyzers;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class CloneSelfRegistrationAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "PCAS0002";

    private static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor
    (
        DiagnosticId,
        "CloneSelf implementation must register its clone first",
        "CloneSelf implementations of reference types must register this and the returned clone before cloning children. Use CloneContext.Register(this, clone) to register the clone.",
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

                startContext.RegisterSyntaxNodeAction
                (
                    syntaxContext => AnalyzeCloneSelfImplementation(syntaxContext, cloneableType, cloneContextType),
                    SyntaxKind.MethodDeclaration
                );
            }
        );
    }

    private static void AnalyzeCloneSelfImplementation(SyntaxNodeAnalysisContext Context, INamedTypeSymbol CloneableType, INamedTypeSymbol CloneContextType)
    {
        MethodDeclarationSyntax methodDeclaration = (MethodDeclarationSyntax)Context.Node;
        IMethodSymbol? CloneMethod = Context.SemanticModel.GetDeclaredSymbol(methodDeclaration, Context.CancellationToken);

        if ((CloneMethod == null) ||
        (CloneMethod.IsAbstract == true) ||
        (CloneMethod.ContainingType.IsReferenceType == false) ||
        (CloneAnalyzerUtilities.ImplementsCloneSelf(CloneMethod, CloneableType) == false))
        {
            return;
        }

        if (methodDeclaration.Body == null)
        {
            Context.ReportDiagnostic(Diagnostic.Create(Rule, methodDeclaration.Identifier.GetLocation()));
            return;
        }

        SemanticModel semanticModel = Context.SemanticModel;
        BlockSyntax body = methodDeclaration.Body;
        InvocationExpressionSyntax? registrationInvocation = null;
        ILocalSymbol? registeredClone = null;
        int contextRegistrationCount = 0;
        int validRegistrationCount = 0;

        foreach (StatementSyntax statement in body.Statements)
        {
            ExpressionStatementSyntax? expressionStatement = statement as ExpressionStatementSyntax;
            InvocationExpressionSyntax? invocation = expressionStatement?.Expression as InvocationExpressionSyntax;
            if (invocation == null)
            {
                continue;
            }

            IMethodSymbol? targetMethod = semanticModel.GetSymbolInfo(invocation, Context.CancellationToken).Symbol as IMethodSymbol;
            if (IsCloneContextMethod(targetMethod, CloneContextType, "Register") == false)
            {
                continue;
            }

            if (IsInvokedOnCloneContextParameter(invocation, CloneMethod, CloneContextType, semanticModel, Context.CancellationToken) == false)
            {
                continue;
            }

            contextRegistrationCount++;

            if (TryGetRegisteredClone(invocation, semanticModel, Context.CancellationToken, out ILocalSymbol? clone) == true)
            {
                validRegistrationCount++;
                registrationInvocation = invocation;
                registeredClone = clone;
            }
        }

        if ((contextRegistrationCount != 1) ||
        (validRegistrationCount != 1) ||
        (registrationInvocation == null) ||
        (registeredClone == null))
        {
            Context.ReportDiagnostic(Diagnostic.Create(Rule, methodDeclaration.Identifier.GetLocation()));
            return;
        }

        IEnumerable<SyntaxNode> methodNodes = body.DescendantNodes
        (
            node =>
            (node is AnonymousFunctionExpressionSyntax) == false &&
            (node is LocalFunctionStatementSyntax) == false
        );

        foreach (InvocationExpressionSyntax invocation in methodNodes.OfType<InvocationExpressionSyntax>())
        {
            IMethodSymbol? targetMethod = semanticModel.GetSymbolInfo(invocation, Context.CancellationToken).Symbol as IMethodSymbol;
            if ((IsCloneContextMethod(targetMethod, CloneContextType, "CloneSelf") == true) &&
            (invocation.SpanStart < registrationInvocation.SpanStart))
            {
                Context.ReportDiagnostic(Diagnostic.Create(Rule, invocation.GetLocation()));
                return;
            }
        }

        ReturnStatementSyntax[] returnStatements = methodNodes.OfType<ReturnStatementSyntax>().ToArray();
        if (returnStatements.Length == 0)
        {
            Context.ReportDiagnostic(Diagnostic.Create(Rule, methodDeclaration.Identifier.GetLocation()));
            return;
        }

        foreach (ReturnStatementSyntax returnStatement in returnStatements)
        {
            ILocalSymbol? returnedClone = null;

            if (returnStatement.Expression != null)
            {
                IOperation? returnOperation = semanticModel.GetOperation(returnStatement.Expression, Context.CancellationToken);
                returnedClone = GetLocalReference(returnOperation);
            }

            if ((returnStatement.SpanStart < registrationInvocation.SpanStart) ||
            (SymbolEqualityComparer.Default.Equals(returnedClone, registeredClone) == false))
            {
                Context.ReportDiagnostic(Diagnostic.Create(Rule, returnStatement.GetLocation()));
                return;
            }
        }

        foreach (AssignmentExpressionSyntax assignment in methodNodes.OfType<AssignmentExpressionSyntax>())
        {
            if (assignment.SpanStart <= registrationInvocation.SpanStart)
            {
                continue;
            }

            ISymbol? assignedSymbol = semanticModel.GetSymbolInfo(assignment.Left, Context.CancellationToken).Symbol;
            if (SymbolEqualityComparer.Default.Equals(assignedSymbol, registeredClone))
            {
                Context.ReportDiagnostic(Diagnostic.Create(Rule, assignment.GetLocation()));
                return;
            }
        }

        foreach (ArgumentSyntax argument in methodNodes.OfType<ArgumentSyntax>())
        {
            if (argument.RefOrOutKeyword.RawKind == 0)
            {
                continue;
            }

            IOperation? argumentOperation = semanticModel.GetOperation(argument.Expression, Context.CancellationToken);
            ILocalSymbol? argumentLocal = GetLocalReference(argumentOperation);

            if ((argument.SpanStart > registrationInvocation.SpanStart) &&
            (SymbolEqualityComparer.Default.Equals(argumentLocal, registeredClone)))
            {
                Context.ReportDiagnostic(Diagnostic.Create(Rule, argument.GetLocation()));
                return;
            }
        }
    }

    private static bool IsCloneContextMethod(IMethodSymbol? Method, INamedTypeSymbol CloneContextType, string MethodName)
    {
        return ((Method != null) && (Method.Name == MethodName) && SymbolEqualityComparer.Default.Equals(Method.ContainingType.OriginalDefinition, CloneContextType));
    }

    private static bool IsInvokedOnCloneContextParameter(InvocationExpressionSyntax Invocation, IMethodSymbol CloneMethod, INamedTypeSymbol CloneContextType, SemanticModel SemanticModel, System.Threading.CancellationToken CancellationToken)
    {
        MemberAccessExpressionSyntax? memberAccess = Invocation.Expression as MemberAccessExpressionSyntax;
        if (memberAccess == null)
        {
            return false;
        }

        IParameterSymbol? receiver = SemanticModel.GetSymbolInfo(memberAccess.Expression, CancellationToken).Symbol as IParameterSymbol;
        if ((receiver == null) ||
        (SymbolEqualityComparer.Default.Equals(receiver.Type, CloneContextType) == false))
        {
            return false;
        }

        foreach (IParameterSymbol parameter in CloneMethod.Parameters)
        {
            if (SymbolEqualityComparer.Default.Equals(receiver, parameter))
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryGetRegisteredClone(InvocationExpressionSyntax Invocation, SemanticModel SemanticModel, System.Threading.CancellationToken CancellationToken, out ILocalSymbol? Clone)
    {
        Clone = null;

        SeparatedSyntaxList<ArgumentSyntax> arguments = Invocation.ArgumentList.Arguments;
        if ((arguments.Count != 2) ||
        (arguments[0].NameColon != null) ||
        (arguments[1].NameColon != null) ||
        (arguments[0].RefOrOutKeyword.RawKind != 0) ||
        (arguments[1].RefOrOutKeyword.RawKind != 0))
        {
            return false;
        }

        IOperation? originalOperation = SemanticModel.GetOperation(arguments[0].Expression, CancellationToken);
        IOperation? cloneOperation = SemanticModel.GetOperation(arguments[1].Expression, CancellationToken);

        if (IsThisReference(originalOperation) == false)
        {
            return false;
        }

        Clone = GetLocalReference(cloneOperation);
        return Clone != null;
    }

    private static bool IsThisReference(IOperation? Operation)
    {
        IOperation? operation = RemoveConversions(Operation);
        return ((operation is IInstanceReferenceOperation instanceReference) && (instanceReference.ReferenceKind == InstanceReferenceKind.ContainingTypeInstance));
    }

    private static ILocalSymbol? GetLocalReference(IOperation? Operation)
    {
        IOperation? operation = RemoveConversions(Operation);
        return (operation as ILocalReferenceOperation)?.Local;
    }

    private static IOperation? RemoveConversions(IOperation? Operation)
    {
        IOperation? operation = Operation;

        while (operation != null)
        {
            if (operation is IConversionOperation conversion)
            {
                operation = conversion.Operand;
                continue;
            }

            if (operation is IParenthesizedOperation parenthesized)
            {
                operation = parenthesized.Operand;
                continue;
            }

            break;
        }

        return operation;
    }
}