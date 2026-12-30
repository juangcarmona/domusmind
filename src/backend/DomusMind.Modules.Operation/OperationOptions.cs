using Microsoft.Extensions.Configuration;

namespace DomusMind.Modules.Operation;

/// <summary>Configuration section "Operation". Every default is the smallest reversible choice recorded in the change design.</summary>
internal sealed class OperationOptions
{
    public const string Section = "Operation";

    /// <summary>How long a claimed request is held for a node before it is released (readings) or marked unknown (actions).</summary>
    public TimeSpan LeaseDuration { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>An observation or a call older than this is no longer fresh: three default poll intervals of five minutes.</summary>
    public TimeSpan FreshnessWindow { get; set; } = TimeSpan.FromMinutes(15);

    /// <summary>How long the operator's confirmation of a change can still be used to queue it.</summary>
    public TimeSpan ConfirmationLifetime { get; set; } = TimeSpan.FromMinutes(10);

    public TimeSpan EnrolmentTokenLifetime { get; set; } = TimeSpan.FromHours(1);

    public NodeEndpointOptions NodeEndpoint { get; set; } = new();
    public bool RepositoryPreparationEnabled { get; set; }
    public string RepositoryPreparationModel { get; set; } = string.Empty;
    public bool RepositoryApplicationEnabled { get; set; }
    public bool IsolatedDiagnosisEnabled { get; set; }
    public string IsolatedDiagnosisModel { get; set; } = string.Empty;

    public static OperationOptions From(IConfiguration configuration) =>
        configuration.GetSection(Section).Get<OperationOptions>() ?? new OperationOptions();
}

/// <summary>The mutual TLS listener for node calls. A port of 0 leaves it off.</summary>
internal sealed class NodeEndpointOptions
{
    public int Port { get; set; }

    public string Address { get; set; } = "0.0.0.0";

    /// <summary>PEM certificate (chain) the core presents to nodes.</summary>
    public string? ServerCertificatePath { get; set; }

    public string? ServerCertificateKeyPath { get; set; }

    /// <summary>PEM certificate of the authority the operator issues node certificates from. The core never holds a signing key.</summary>
    public string? TrustAnchorPath { get; set; }

    public bool Enabled => Port > 0;
}

internal static class OperationPolicies
{
    /// <summary>Authorization policy of the operator route group.</summary>
    public const string Operator = "OperationOperator";

    /// <summary>Role claim that marks the operator.</summary>
    public const string OperatorRole = "operator";
}
