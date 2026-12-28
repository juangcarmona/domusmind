using Microsoft.CodeAnalysis;

namespace DomusMind.ArchitectureAnalyzers;

/// <summary>Stable rule IDs and the shared descriptor category (ADR-0024).</summary>
public static class ArchitectureRules
{
    public const string Category = "DomusMind.Architecture";

    public const string MessagesAndHandlersInternal = "DMARCH001";
    public const string ModuleReferencesOnlyContracts = "DMARCH002";
    public const string DomainEntitiesNotPublic = "DMARCH003";
    public const string NoDomainTypeInApiSurface = "DMARCH004";
    public const string NoControllersInModules = "DMARCH005";
    public const string OneHandlerPerFile = "DMARCH006";
}
