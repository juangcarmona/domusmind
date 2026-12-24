namespace DomusMind.Node.Actions;

/// <summary>State of one systemd unit as reported by the manager.</summary>
public sealed record UnitState(string Load, string Active, string Sub);

/// <summary>The only way the node touches a service manager: read a unit's state, restart a unit (ADR-0019).</summary>
public interface IUnitControl
{
    /// <summary>The unit state, or null when it cannot be read.</summary>
    Task<UnitState?> GetStateAsync(string unit, CancellationToken cancellationToken);

    /// <summary>True when the restart command ran and exited successfully. Throws when the outcome cannot be known.</summary>
    Task<bool> RestartAsync(string unit, CancellationToken cancellationToken);
}
