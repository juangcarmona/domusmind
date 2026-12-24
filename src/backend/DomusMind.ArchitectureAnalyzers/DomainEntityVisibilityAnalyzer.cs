using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace DomusMind.ArchitectureAnalyzers;

/// <summary>Domain entities and aggregates are not public outside their module (ADR-0023, ADR-0024).</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DomainEntityVisibilityAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        ArchitectureRules.DomainEntitiesNotPublic,
        title: "DomainEntitiesNotPublic",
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
            if (TypeFacts.IsModuleImplementation(start.Compilation.AssemblyName))
            {
                start.RegisterSymbolAction(Analyze, SymbolKind.NamedType);
            }
        });
    }

    private static void Analyze(SymbolAnalysisContext context)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        if (type.DeclaredAccessibility == Accessibility.Public
            && !TypeFacts.IsDomainAbstraction(type)
            && TypeFacts.IsEntity(type))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                Rule, type.Locations[0], $"Domain entity or aggregate '{type.Name}' must not be public."));
        }
    }
}
