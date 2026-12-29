namespace DomusMind.Api.Tests.Guardrails;

/// <summary>Who may call each endpoint, in architecture/endpoint-access.txt. One line per endpoint: 'VERB /route | audience | source'.</summary>
internal static class AccessMatrix
{
    public const string Public = "public";
    public const string Agent = "agent";
    public const string Operator = "operator";
    public const string Member = "member";
    public const string Owner = "owner";
    public const string Manager = "manager";
    public const string ByRule = "by-rule";

    /// <summary>Nobody has decided the audience yet. The entries of today are listed; a pull request cannot add one.</summary>
    public const string Unreviewed = "unreviewed";

    public static readonly string[] Audiences = [Public, Agent, Operator, Member, Owner, Manager, ByRule, Unreviewed];

    internal sealed record Entry(string Endpoint, string Audience, string Source);

    public static IReadOnlyList<Entry> Read() =>
        Parse(File.ReadAllLines(Path.Combine(RepositoryRoot.Path, "architecture", "endpoint-access.txt")));

    internal static IReadOnlyList<Entry> Parse(IEnumerable<string> lines)
    {
        var entries = lines.Select(line => line.Trim()).Where(line => line.Length > 0 && !line.StartsWith('#')).Select(line =>
        {
            var parts = line.Split('|', StringSplitOptions.TrimEntries);
            if (parts.Length != 3 || parts.Any(string.IsNullOrEmpty) || !Audiences.Contains(parts[1]))
                throw new FormatException($"Expected 'VERB /route | audience | source' but found: {line}");
            return new Entry(parts[0], parts[1], parts[2]);
        }).ToArray();
        if (entries.GroupBy(entry => entry.Endpoint).FirstOrDefault(group => group.Count() > 1) is { } repeated)
            throw new FormatException($"{repeated.Key} is declared more than once");
        return entries;
    }
}
