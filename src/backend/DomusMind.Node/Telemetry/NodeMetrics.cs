using System.Globalization;
using System.Text;
using DomusMind.Node.Policy;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Telemetry;

/// <summary>The node's metrics in the Prometheus text format, written to a textfile (no inbound port, ADR-0019).</summary>
public sealed class NodeMetrics
{
    public const string TextfileName = "domusmind_node.prom";

    /// <summary>The textfile is group-readable so a collector in the node group can read it; the unit's umask would otherwise make it private.</summary>
    public const UnixFileMode FileMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead;

    public const UnixFileMode DirectoryMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.GroupExecute;

    private readonly object _gate = new();
    private readonly Dictionary<NodeResultStatus, long> _requests = Enum.GetValues<NodeResultStatus>().ToDictionary(s => s, _ => 0L);
    private readonly Dictionary<string, long> _refusals = RefusalReasonCodes.All.ToDictionary(r => r, _ => 0L, StringComparer.Ordinal);
    private long _polls;
    private bool _reachable;
    private double? _expiryDays;
    private PolicyInfo? _policy;

    public void IncrementPolls()
    {
        lock (_gate)
        {
            _polls++;
        }
    }

    public void RecordRequest(NodeResultStatus status)
    {
        lock (_gate)
        {
            _requests[status]++;
        }
    }

    public void RecordRefusal(string reason)
    {
        lock (_gate)
        {
            _refusals[reason] = _refusals.GetValueOrDefault(reason) + 1;
        }
    }

    public void SetCoreReachable(bool reachable)
    {
        lock (_gate)
        {
            _reachable = reachable;
        }
    }

    public void SetCertificateExpiryDays(double days)
    {
        lock (_gate)
        {
            _expiryDays = days;
        }
    }

    public void SetPolicy(PolicyInfo policy)
    {
        lock (_gate)
        {
            _policy = policy;
        }
    }

    public string Render()
    {
        lock (_gate)
        {
            var text = new StringBuilder();
            Header(text, "domusmind_node_polls_total", "counter", "Poll cycles started.");
            text.Append("domusmind_node_polls_total ").Append(_polls.ToString(CultureInfo.InvariantCulture)).Append('\n');

            Header(text, "domusmind_node_requests_total", "counter", "Requests handled, by outcome.");
            foreach (var (status, count) in _requests)
            {
                Sample(text, "domusmind_node_requests_total", "outcome", status.ToString().ToLowerInvariant(), count);
            }

            Header(text, "domusmind_node_refusals_total", "counter", "Requests refused by the local policy, by reason code.");
            foreach (var (reason, count) in _refusals.OrderBy(r => r.Key, StringComparer.Ordinal))
            {
                Sample(text, "domusmind_node_refusals_total", "reason", reason, count);
            }

            Header(text, "domusmind_node_core_reachable", "gauge", "1 when the last poll reached the core.");
            text.Append("domusmind_node_core_reachable ").Append(_reachable ? '1' : '0').Append('\n');

            if (_expiryDays is { } days)
            {
                Header(text, "domusmind_node_certificate_expiry_days", "gauge", "Days until the node certificate expires.");
                text.Append("domusmind_node_certificate_expiry_days ").Append(days.ToString("R", CultureInfo.InvariantCulture)).Append('\n');
            }

            if (_policy is { } policy)
            {
                Header(text, "domusmind_node_policy_info", "gauge", "Version and SHA-256 of the loaded policy file.");
                text.Append("domusmind_node_policy_info{version=\"").Append(Escape(policy.Version)).Append("\",hash=\"").Append(Escape(policy.Hash)).Append("\"} 1\n");
            }

            return text.ToString();
        }
    }

    /// <summary>Writes the text to a temporary file in the same directory and renames it, so a collector never reads half a file.</summary>
    public void WriteTextfile(string directory)
    {
        if (OperatingSystem.IsWindows())
        {
            Directory.CreateDirectory(directory);
        }
        else
        {
            Directory.CreateDirectory(directory, DirectoryMode);
            // mkdir applies the umask (UMask=0077 turns 0750 into 0700) and never corrects an existing directory; chmod does neither.
            File.SetUnixFileMode(directory, DirectoryMode);
        }

        var temp = Path.Combine(directory, "." + TextfileName + ".tmp");
        File.WriteAllText(temp, Render());
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(temp, FileMode);
        }

        File.Move(temp, Path.Combine(directory, TextfileName), overwrite: true);
    }

    private static void Header(StringBuilder text, string name, string type, string help) =>
        text.Append("# HELP ").Append(name).Append(' ').Append(help).Append("\n# TYPE ").Append(name).Append(' ').Append(type).Append('\n');

    private static void Sample(StringBuilder text, string name, string label, string value, long count) =>
        text.Append(name).Append('{').Append(label).Append("=\"").Append(Escape(value)).Append("\"} ")
            .Append(count.ToString(CultureInfo.InvariantCulture)).Append('\n');

    private static string Escape(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal).Replace("\n", "\\n", StringComparison.Ordinal);
}
