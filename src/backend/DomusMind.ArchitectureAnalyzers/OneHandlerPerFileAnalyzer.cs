using System.Collections.Immutable;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace DomusMind.ArchitectureAnalyzers;

/// <summary>A use-case file holds exactly one handler (ADR-0026, ADR-0024).</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class OneHandlerPerFileAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        ArchitectureRules.OneHandlerPerFile,
        title: "OneHandlerPerFile",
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
        context.RegisterCompilationStartAction(start =>
        {
            if (!TypeFacts.IsModuleImplementation(start.Compilation.AssemblyName))
            {
                return;
            }

            var handlers = new ConcurrentBag<INamedTypeSymbol>();
            start.RegisterSymbolAction(c =>
            {
                var type = (INamedTypeSymbol)c.Symbol;
                if (TypeFacts.IsHandler(type))
                {
                    handlers.Add(type);
                }
            }, SymbolKind.NamedType);
            start.RegisterCompilationEndAction(c => Report(c, handlers));
        });
    }

    private static void Report(CompilationAnalysisContext context, IEnumerable<INamedTypeSymbol> handlers)
    {
        var byFile = handlers
            .SelectMany(h => h.Locations.Where(l => l.IsInSource).Take(1).Select(l => (File: l.SourceTree!.FilePath, Type: h, Location: l)))
            .GroupBy(x => x.File);

        foreach (var file in byFile.Where(g => g.Count() > 1))
        {
            foreach (var extra in file.OrderBy(x => x.Location.SourceSpan.Start).Skip(1))
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    Rule, extra.Location, $"Handler '{extra.Type.Name}' shares its file with another handler; use one file per use case."));
            }
        }
    }
}
