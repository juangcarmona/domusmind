using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Platform.Skills;

/// <summary>
/// The platform operators of this installation: signed-in users named in configuration section "Platform:Operators". The product
/// model names the role but not how it is assigned (recorded gap), so the smallest reversible option is an explicit list of user
/// identifiers. Being an operator grants no household membership or access to family content.
/// </summary>
internal sealed class PlatformOperatorOptions
{
    public const string Section = "Platform:Operators";

    public List<Guid> UserIds { get; set; } = [];
}

internal interface IPlatformOperators
{
    bool IsOperator(Guid userId);
}

internal sealed class ConfiguredPlatformOperators(IOptions<PlatformOperatorOptions> options) : IPlatformOperators
{
    public bool IsOperator(Guid userId) => userId != Guid.Empty && options.Value.UserIds.Contains(userId);
}
