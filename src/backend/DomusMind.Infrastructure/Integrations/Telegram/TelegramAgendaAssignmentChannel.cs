using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Modules.Platform.Contracts;

namespace DomusMind.Infrastructure.Integrations.Telegram;

internal sealed class TelegramAgendaAssignmentChannel(TelegramRecurringAgendaAudience audience, TelegramSendPacer pacer,
    ITelegramMessages messages, TimeProvider clock) : IPublicationChannel
{
    public PublicationDestination Destination => PublicationDestination.TelegramFamilyGroup;

    public async Task<DeliveryReport> SendAsync(Guid householdId, string deliveryKey, string text,
        PublicationAudience target, CancellationToken ct)
    {
        if (target.ScopeVersion is not { } version || target.AgendaDay is not { } day
            || await audience.ReviewScopeAsync(householdId, target.RecipientUserId, ct) is not { } scope
            || scope.Version != version)
            return new(DeliveryOutcome.Failed, "assignment_scope_changed");

        var reading = await audience.ReadForDeliveryAsync(householdId, target.RecipientUserId, version, day, ct);
        if (reading is not { } agenda) return new(DeliveryOutcome.Failed, "agenda_unavailable");

        // A single Bot API message is the logical delivery. Reject oversized content rather than truncating the Agenda.
        var body = target.AgentName + "\n" + agenda.Body + (text.Length == 0 ? "" : "\n\n" + text);
        if (body.Length > 3500) return new(DeliveryOutcome.Failed, "agenda_too_large");

        using var pacing = await pacer.EnterAsync(agenda.Access.Pairing.BotId, agenda.Access.Pairing.ChatId, ct);
        if (await audience.ReviewScopeAsync(householdId, target.RecipientUserId, ct) is not { } live || live.Version != version)
            return new(DeliveryOutcome.Failed, "assignment_scope_changed");
        var local = TimeZoneInfo.ConvertTime(clock.GetUtcNow(), TimeZoneInfo.FindSystemTimeZoneById(live.HouseholdZone));
        if (TelegramPublicationTiming.IsQuiet(TimeOnly.FromDateTime(local.DateTime), live.QuietStart, live.QuietEnd))
            return new(DeliveryOutcome.Failed, "quiet_hours");
        if (await audience.ReadForDeliveryAsync(householdId, target.RecipientUserId, version, day, ct) is not { } refreshed
            || refreshed.Body != agenda.Body)
            return new(DeliveryOutcome.Failed, "agenda_changed");

        var result = await messages.SendPlainAsync(refreshed.Access.Pairing.ChatId, body, null, ct);
        return result.Outcome switch
        {
            "Confirmed" => new(DeliveryOutcome.Delivered),
            "Rejected" => new(DeliveryOutcome.Failed, result.Reason),
            _ => new(DeliveryOutcome.Uncertain, result.Reason),
        };
    }

    // Telegram provides no client idempotency key and the trigger claim is the durable send fence.
    public Task<DeliveryCheck> CheckAsync(Guid householdId, string deliveryKey, PublicationAudience audience, CancellationToken ct) =>
        Task.FromResult(DeliveryCheck.Unknown);
}
