namespace DomusMind.Application.Abstractions.Integrations.Telegram;

public interface IChatPlanNotices
{
    Task<Guid?> GroupAsync(Guid family, CancellationToken ct);
    Task QueueAsync(Guid family, Guid group, Guid plan, CancellationToken ct);
}
