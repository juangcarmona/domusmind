using System.Collections.Immutable;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace DomusMind.ArchitectureAnalyzers;

/// <summary>API and contract types never expose a domain type (ADR-0024).</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DomainTypeExposureAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        ArchitectureRules.NoDomainTypeInApiSurface,
        title: "NoDomainTypeInApiSurface",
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
            if (TypeFacts.IsApiSurfaceAssembly(start.Compilation.AssemblyName))
            {
                start.RegisterSymbolAction(Analyze, SymbolKind.NamedType);
            }
        });
    }

    private static void Analyze(SymbolAnalysisContext context)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        if (TypeFacts.IsDomainNamespace(type.ContainingNamespace) || !TypeFacts.IsExternallyVisible(type))
        {
            return;
        }

        foreach (var baseType in DeclaredBaseTypes(context, type))
        {
            Check(context, type, baseType, type.Locations[0], "base type");
        }

        foreach (var member in type.GetMembers().Where(m => !m.IsImplicitlyDeclared || m.Kind == SymbolKind.Property))
        {
            if (member.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal))
            {
                continue;
            }

            foreach (var used in SignatureTypes(member))
            {
                Check(context, type, used, member.Locations.FirstOrDefault() ?? type.Locations[0], $"member '{member.Name}'");
            }
        }
    }

    // Read from the base list so an invalid base (for example a sealed type) is still checked.
    private static IEnumerable<ITypeSymbol> DeclaredBaseTypes(SymbolAnalysisContext context, INamedTypeSymbol type)
    {
        foreach (var reference in type.DeclaringSyntaxReferences)
        {
            if (reference.GetSyntax(context.CancellationToken) is not BaseTypeDeclarationSyntax { BaseList: { } list })
            {
                continue;
            }

            var model = context.Compilation.GetSemanticModel(reference.SyntaxTree);
            foreach (var entry in list.Types)
            {
                var resolved = model.GetTypeInfo(entry.Type, context.CancellationToken).Type;
                if (resolved is not null)
                {
                    yield return resolved;
                }
            }
        }
    }

    private static IEnumerable<ITypeSymbol> SignatureTypes(ISymbol member)
    {
        switch (member)
        {
            case IPropertySymbol p:
                yield return p.Type;
                foreach (var parameter in p.Parameters) yield return parameter.Type;
                break;
            case IFieldSymbol f:
                yield return f.Type;
                break;
            case IEventSymbol e:
                yield return e.Type;
                break;
            case IMethodSymbol m when m.MethodKind is MethodKind.Ordinary or MethodKind.Constructor or MethodKind.UserDefinedOperator or MethodKind.Conversion:
                if (m.MethodKind != MethodKind.Constructor) yield return m.ReturnType;
                foreach (var parameter in m.Parameters) yield return parameter.Type;
                break;
        }
    }

    private static void Check(SymbolAnalysisContext context, INamedTypeSymbol owner, ITypeSymbol used, Location location, string where)
    {
        var domain = FindDomainType(used);
        if (domain is not null)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                Rule, location, $"'{owner.Name}' exposes domain type '{domain.Name}' through its {where}."));
        }
    }

    private static ITypeSymbol? FindDomainType(ITypeSymbol type)
    {
        switch (type)
        {
            case IArrayTypeSymbol array:
                return FindDomainType(array.ElementType);
            case INamedTypeSymbol named:
                if (TypeFacts.IsDomainNamespace(named.ContainingNamespace))
                {
                    return named;
                }

                foreach (var argument in named.TypeArguments)
                {
                    var found = FindDomainType(argument);
                    if (found is not null) return found;
                }

                return null;
            default:
                return null;
        }
    }
}
