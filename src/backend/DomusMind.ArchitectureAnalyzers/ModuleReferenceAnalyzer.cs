using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace DomusMind.ArchitectureAnalyzers;

// Red stage (#472): the rule is declared but reports nothing yet.
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ModuleReferenceAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        ArchitectureRules.ModuleReferencesOnlyContracts,
        title: "ModuleReferencesOnlyContracts",
        messageFormat: "{0}",
        category: ArchitectureRules.Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
    }
}
