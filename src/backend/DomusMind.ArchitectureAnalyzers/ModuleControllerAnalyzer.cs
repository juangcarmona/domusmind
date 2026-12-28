using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace DomusMind.ArchitectureAnalyzers;

/// <summary>Controllers live in the API host, never in a module assembly (ADR-0023, ADR-0026).</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ModuleControllerAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        ArchitectureRules.NoControllersInModules,
        title: "NoControllersInModules",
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
        if (TypeFacts.IsController(type))
        {
            context.ReportDiagnostic(Diagnostic.Create(
                Rule, type.Locations[0], $"Controller '{type.Name}' must not live in a module assembly."));
        }
    }
}
