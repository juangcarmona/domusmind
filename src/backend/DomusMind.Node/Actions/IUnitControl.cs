namespace DomusMind.Node.Actions;

/// <summary>State of one systemd unit as reported by the manager.</summary>
public sealed record UnitState(string Load, string Active, string Sub);

/// <summary>The only way the node touches a service manager: read a unit's state, restart a unit, or run a recipe unit to its end (ADR-0019, ADR-0033).</summary>
public interface IUnitControl
{
    /// <summary>The unit state, or null when it cannot be read.</summary>
    Task<UnitState?> GetStateAsync(string unit, CancellationToken cancellationToken);

    /// <summary>True when the restart command ran and exited successfully. Throws when the outcome cannot be known.</summary>
    Task<bool> RestartAsync(string unit, CancellationToken cancellationToken);

    /// <summary>Starts a unit that ends by itself and waits for it. True when it ended well. Throws when the outcome cannot be known.</summary>
    Task<bool> RunAsync(string unit, TimeSpan limit, CancellationToken cancellationToken);
}
