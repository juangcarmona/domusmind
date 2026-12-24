namespace DomusMind.Node.Actions;

/// <summary>Real unit control: runs systemctl as a fixed process start, never through a shell.</summary>
public sealed class SystemctlUnitControl : IUnitControl
{
    public Task<UnitState?> GetStateAsync(string unit, CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task<bool> RestartAsync(string unit, CancellationToken cancellationToken) => throw new NotImplementedException();
}
