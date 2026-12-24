namespace DomusMind.Agents.Host;

/// <summary>Configuration of the agents host. The host knows one outbound address, the core (ADR-0022).</summary>
public sealed class AgentsHostOptions
{
    public const string Section = "Agents";

    /// <summary>Name of the host instance, written into the lease record by the core.</summary>
    public string HostId { get; set; } = Environment.MachineName;

    /// <summary>Folder of the skill files; empty means the <c>skills</c> folder next to the host.</summary>
    public string SkillsRoot { get; set; } = string.Empty;

    /// <summary>Model id sent to the core's model endpoint.</summary>
    public string Model { get; set; } = "dev-stub-1";

    /// <summary>Long-poll wait of one claim call. The core accepts at most 25 seconds.</summary>
    public TimeSpan ClaimWait { get; set; } = TimeSpan.FromSeconds(20);

    /// <summary>Time between heartbeats. Must be well below the core's lease duration (30 seconds).</summary>
    public TimeSpan HeartbeatInterval { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>Pause after a failed call to the core before the next claim.</summary>
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(2);
}

/// <summary>Where the core is and the client credentials of this host. Configuration section "Core".</summary>
public sealed class CoreConnectionOptions
{
    public const string Section = "Core";

    public string BaseUrl { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
}
