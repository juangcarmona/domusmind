using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace DomusMind.ArchitectureAnalyzers;

/// <summary>Commands, queries and handlers are not public; handlers are internal sealed (ADR-0001, ADR-0024)</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class MessageAndHandlerVisibilityAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        ArchitectureRules.MessagesAndHandlersInternal,
        title: "Commands, queries and handlers are not public; handlers are internal sealed (ADR-0001, ADR-0024)",
        messageFormat: "{0}",
        category: ArchitectureRules.Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            if (!TypeFacts.IsModuleImplementation(start.Compilation.AssemblyName))
            {
                return;
            }

            start.RegisterSymbolAction(Analyze, SymbolKind.NamedType);
        });
    }

    private static void Analyze(SymbolAnalysisContext context)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        if (type.ContainingType is not null)
        {
            return;
        }

        if (TypeFacts.IsMessage(type) && type.DeclaredAccessibility == Accessibility.Public)
        {
            Report(context, type, $"Command or query '{type.Name}' must not be public.");
        }
        else if (TypeFacts.IsHandler(type) && (type.DeclaredAccessibility != Accessibility.Internal || !type.IsSealed))
        {
            Report(context, type, $"Handler '{type.Name}' must be internal sealed.");
        }
    }

    private static void Report(SymbolAnalysisContext context, INamedTypeSymbol type, string message) =>
        context.ReportDiagnostic(Diagnostic.Create(Rule, type.Locations[0], message));
}
