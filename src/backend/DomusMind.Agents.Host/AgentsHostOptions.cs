namespace DomusMind.Agents.Host;

/// <summary>Configuration of the agents host. The host knows one outbound address, the core (ADR-0022).</summary>
public sealed class AgentsHostOptions
{
    public const string Section = "Agents";

    /// <summary>Name of the host instance, written into the lease record by the core.</summary>
    public string HostId { get; set; } = Environment.MachineName;

    /// <summary>Folder of the repository skill files that seed the skill store; empty means the <c>skills</c> folder next to the host.</summary>
    public string SkillsRoot { get; set; } = string.Empty;

    /// <summary>Model id sent to the core's model endpoint.</summary>
    public string Model { get; set; } = "dev-stub-1";

    /// <summary>Local model for skill verification through the core. Empty leaves verification unavailable.</summary>
    public string VerifierModel { get; set; } = string.Empty;

    /// <summary>Long-poll wait of one claim call. The core accepts at most 25 seconds.</summary>
    public TimeSpan ClaimWait { get; set; } = TimeSpan.FromSeconds(20);

    /// <summary>Time between heartbeats. Must be well below the core's lease duration (30 seconds).</summary>
    public TimeSpan HeartbeatInterval { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>Time between two reads of a delegated part while Owl waits for it.</summary>
    public TimeSpan SpecialistPollInterval { get; set; } = TimeSpan.FromSeconds(2);

    /// <summary>Time kept before the request deadline for Owl to write its answer; Owl stops waiting for a part this long before the deadline.</summary>
    public TimeSpan SpecialistWaitReserve { get; set; } = TimeSpan.FromSeconds(20);

    /// <summary>
    /// How many items this host runs at once, each in its own claim loop. At least 2: Owl holds one loop while it waits for a part,
    /// and the part needs another. Owls waiting on every loop leave their parts unclaimed until the request deadline, which Owl reports as a missing part.
    /// </summary>
    public int Concurrency { get; set; } = 4;

    /// <summary>Pause after a failed call to the core before the next claim.</summary>
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(2);
}

/// <summary>Where the core is and the client credentials of this host. Configuration section "Core".</summary>
public sealed class CoreConnectionOptions
{
    public const string Section = "Core";

    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>
    /// The core's canonical HTTPS origin. The Production core answers only requests addressed to that origin over HTTPS and
    /// takes the scheme and host from forwarded headers sent by a trusted proxy. When this is set, the host sends those headers
    /// on every call to the core, so it can use the internal address in <see cref="BaseUrl"/> and the core trusts the
    /// network the host runs in. Empty means no forwarded headers (development, where the core has no origin boundary).
    /// </summary>
    public string Origin { get; set; } = string.Empty;

    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
}
