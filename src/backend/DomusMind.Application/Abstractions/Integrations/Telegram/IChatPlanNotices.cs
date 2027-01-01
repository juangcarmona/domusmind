namespace DomusMind.Application.Abstractions.Integrations.Telegram;

public sealed record PlanAudience(Guid Id, long Generation, long Revision, long BotId, long ChatId,
    long Epoch, long ConsentRevision, string Bindings, Guid GrantId, long GrantRevision);

public interface IChatPlanNotices
{
    Task<PlanAudience?> GroupAsync(Guid family, CancellationToken ct);
    Task QueueAsync(Guid family, PlanAudience group, Guid plan, CancellationToken ct);
}
