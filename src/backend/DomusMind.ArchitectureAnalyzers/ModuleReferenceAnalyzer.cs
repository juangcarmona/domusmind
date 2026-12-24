using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace DomusMind.ArchitectureAnalyzers;

/// <summary>A module references another module only through its .Contracts assembly (ADR-0023, ADR-0024).</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ModuleReferenceAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        ArchitectureRules.ModuleReferencesOnlyContracts,
        title: "ModuleReferencesOnlyContracts",
        messageFormat: "{0}",
        category: ArchitectureRules.Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        customTags: WellKnownDiagnosticTags.CompilationEnd);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationAction(Analyze);
    }

    private static void Analyze(CompilationAnalysisContext context)
    {
        var self = context.Compilation.AssemblyName;
        if (!TypeFacts.IsModuleAssembly(self))
        {
            return;
        }

        var tree = context.Compilation.SyntaxTrees.OrderBy(t => t.FilePath, System.StringComparer.Ordinal).FirstOrDefault();
        var location = tree is null ? Location.None : Location.Create(tree, default);
        var ownModule = TypeFacts.ModuleName(self!);
        foreach (var reference in context.Compilation.ReferencedAssemblyNames)
        {
            var name = reference.Name;
            if (!TypeFacts.IsModuleAssembly(name)
                || TypeFacts.IsContractsAssembly(name)
                || TypeFacts.ModuleName(name) == ownModule)
            {
                continue;
            }

            context.ReportDiagnostic(Diagnostic.Create(
                Rule,
                location,
                $"'{self}' references '{name}'; reference '{name}.Contracts' instead."));
        }
    }
}
