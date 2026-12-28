using System.Collections.Immutable;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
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

        foreach (var baseType in DeclaredBaseTypes(type))
        {
            Check(context, type, baseType, type.Locations[0], "base type");
        }

        foreach (var member in type.GetMembers().Where(m => !m.IsImplicitlyDeclared || m.Kind == SymbolKind.Property || m.Name == "Invoke"))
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

    private static IEnumerable<ITypeSymbol> DeclaredBaseTypes(INamedTypeSymbol type)
    {
        if (type.BaseType is { SpecialType: not SpecialType.System_Object } baseType)
        {
            yield return baseType;
        }

        foreach (var iface in type.Interfaces)
        {
            yield return iface;
        }

        foreach (var constraint in type.TypeParameters.SelectMany(t => t.ConstraintTypes))
        {
            yield return constraint;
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
            case IMethodSymbol m when m.MethodKind is MethodKind.Ordinary or MethodKind.Constructor or MethodKind.UserDefinedOperator or MethodKind.Conversion or MethodKind.DelegateInvoke:
                if (m.MethodKind != MethodKind.Constructor) yield return m.ReturnType;
                foreach (var parameter in m.Parameters) yield return parameter.Type;
                foreach (var constraint in m.TypeParameters.SelectMany(t => t.ConstraintTypes)) yield return constraint;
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
