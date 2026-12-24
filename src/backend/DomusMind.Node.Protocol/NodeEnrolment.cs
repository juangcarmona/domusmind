namespace DomusMind.Node.Protocol;

/// <summary>What a node sends to enrol: the one-time token and its name. Nothing else (ADR-0019).</summary>
public sealed record NodeEnrolment(string Token, string NodeName);

/// <summary>The three routes of the node group. Slice 4 maps them in the core.</summary>
public static class NodeRoutes
{
    public const string Enrol = "/node/enrol";
    public const string Claim = "/node/claim";
    public const string Results = "/node/results";
}
