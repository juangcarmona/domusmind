using System.Text.RegularExpressions;
using DomusMind.Agents.Host.Skills;

namespace DomusMind.Agents.Host.Tests.Skills;

/// <summary>
/// The scripted model of the verifier tests. By default it answers with the instructions themselves and "asks" for every
/// backticked word in them, so a judge on the reply is a judge on what the skill text says. Every call is recorded.
/// </summary>
internal sealed partial class ScriptedVerifierModel(Func<string, string, VerifierReply>? script = null) : IVerifierModel
{
    private readonly object gate = new();
    private readonly List<(string Instructions, string Input)> calls = [];

    [GeneratedRegex("`(?<name>[a-z_]+)`", RegexOptions.CultureInvariant)]
    private static partial Regex Backticked();

    public IReadOnlyList<(string Instructions, string Input)> Calls
    {
        get
        {
            lock (gate) return [.. calls];
        }
    }

    public Task<VerifierReply> RunAsync(string instructions, string input, CancellationToken cancellationToken)
    {
        lock (gate) calls.Add((instructions, input));
        return Task.FromResult(script?.Invoke(instructions, input)
            ?? new VerifierReply(instructions, [.. Backticked().Matches(instructions).Select(m => m.Groups["name"].Value).Distinct()]));
    }
}
