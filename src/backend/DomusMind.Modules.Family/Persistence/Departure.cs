namespace DomusMind.Modules.Family.Persistence;

internal sealed class Departure
{
    public Guid MemberId { get; init; }
    public int SessionVersion { get; init; }
    public Guid Token { get; set; }
    public int Step { get; set; }
}
