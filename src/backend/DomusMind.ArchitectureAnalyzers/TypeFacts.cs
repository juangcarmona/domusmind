using System;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace DomusMind.ArchitectureAnalyzers;

/// <summary>Shared symbol and assembly-scope helpers for the DMARCH rules.</summary>
internal static class TypeFacts
{
    private const string ModulePrefix = "DomusMind.Modules.";
    private const string ContractsSuffix = ".Contracts";
    private const string MessagingNamespace = "DomusMind.Application.Abstractions.Messaging";
    private const string DomainAbstractionsNamespace = "DomusMind.Domain.Abstractions";

    /// <summary>A module implementation assembly: DomusMind.Modules.X, not its .Contracts assembly.</summary>
    public static bool IsModuleImplementation(string? assemblyName) =>
        assemblyName is not null
        && assemblyName.StartsWith(ModulePrefix, StringComparison.Ordinal)
        && !assemblyName.EndsWith(ContractsSuffix, StringComparison.Ordinal);

    public static bool IsModuleAssembly(string? assemblyName) =>
        assemblyName is not null && assemblyName.StartsWith(ModulePrefix, StringComparison.Ordinal);

    public static bool IsContractsAssembly(string assemblyName) =>
        assemblyName.EndsWith(ContractsSuffix, StringComparison.Ordinal);

    /// <summary>The module name of a module assembly (the segment after DomusMind.Modules.).</summary>
    public static string ModuleName(string assemblyName)
    {
        var rest = assemblyName.Substring(ModulePrefix.Length);
        var dot = rest.IndexOf('.');
        return dot < 0 ? rest : rest.Substring(0, dot);
    }

    /// <summary>Assemblies whose public surface is HTTP or contract surface (DMARCH004).</summary>
    public static bool IsApiSurfaceAssembly(string? assemblyName) =>
        assemblyName is "DomusMind.Api" or "DomusMind.Contracts" or "DomusMind.Mcp"
        || (IsModuleAssembly(assemblyName) && IsContractsAssembly(assemblyName!));

    public static bool IsDomainNamespace(INamespaceSymbol? ns)
    {
        var name = ns?.ToDisplayString() ?? string.Empty;
        return name == "DomusMind.Domain" || name.StartsWith("DomusMind.Domain.", StringComparison.Ordinal);
    }

    public static bool IsMessage(INamedTypeSymbol type) =>
        type.AllInterfaces.Any(i => IsMessaging(i, "ICommand", "IQuery"));

    public static bool IsHandler(INamedTypeSymbol type) =>
        !type.IsAbstract
        && type.TypeKind is TypeKind.Class or TypeKind.Struct
        && type.AllInterfaces.Any(i => IsMessaging(i, "ICommandHandler", "IQueryHandler"));

    public static bool IsEntity(INamedTypeSymbol type)
    {
        for (var b = type.BaseType; b is not null; b = b.BaseType)
        {
            if ((b.Name is "Entity" or "AggregateRoot")
                && b.ContainingNamespace.ToDisplayString() == DomainAbstractionsNamespace)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The Entity and AggregateRoot base classes themselves.</summary>
    public static bool IsDomainAbstraction(INamedTypeSymbol type) =>
        type.ContainingNamespace.ToDisplayString() == DomainAbstractionsNamespace;

    public static bool IsController(INamedTypeSymbol type)
    {
        for (var b = type.BaseType; b is not null; b = b.BaseType)
        {
            if (b.Name == "ControllerBase" && b.ContainingNamespace.ToDisplayString() == "Microsoft.AspNetCore.Mvc")
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>True when the symbol can be reached from outside its assembly.</summary>
    public static bool IsExternallyVisible(ISymbol symbol)
    {
        for (var s = symbol; s is not null && s.Kind != SymbolKind.Namespace; s = s.ContainingSymbol)
        {
            if (s.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsMessaging(INamedTypeSymbol iface, params string[] names) =>
        iface.IsGenericType
        && Array.IndexOf(names, iface.Name) >= 0
        && iface.ContainingNamespace.ToDisplayString() == MessagingNamespace;
}
