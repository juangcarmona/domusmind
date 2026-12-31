using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Modules.Family.Contracts;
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
            || await audience.ReadForDeliveryAsync(householdId, target.RecipientUserId, version, day, ct) is not { } agenda)
            return new(DeliveryOutcome.Failed, "agenda_unavailable");

        var body = agenda.Body + (text.Length == 0 ? "" : "\n\n" + text);
        var parts = TelegramAssignmentText.CompleteParts(target.AgentName, body);
        if (parts.Count == 0) return new(DeliveryOutcome.Failed, "agenda_too_large");

        var sent = 0;
        foreach (var part in parts)
        {
            using var pacing = await pacer.EnterAsync(agenda.Access.Pairing.BotId, agenda.Access.Pairing.ChatId, ct);
            if (await audience.ReadForDeliveryAsync(householdId, target.RecipientUserId, version, day, ct) is not { } refreshed
                || refreshed.Body != agenda.Body
                || await audience.ReviewScopeAsync(householdId, target.RecipientUserId, ct) is not { } live || live.Version != version)
                return new(sent == 0 ? DeliveryOutcome.Failed : DeliveryOutcome.Uncertain, "agenda_or_scope_changed");

            var local = TimeZoneInfo.ConvertTime(clock.GetUtcNow(), TimeZoneInfo.FindSystemTimeZoneById(live.HouseholdZone));
            if (DateOnly.FromDateTime(local.DateTime) != day)
                return new(sent == 0 ? DeliveryOutcome.Failed : DeliveryOutcome.Uncertain, "agenda_day_ended");
            if (new QuietHours(live.QuietStart, live.QuietEnd).Contains(TimeOnly.FromDateTime(local.DateTime)))
                return new(sent == 0 ? DeliveryOutcome.Failed : DeliveryOutcome.Uncertain, "quiet_hours");

            var result = await messages.SendPlainAsync(refreshed.Access.Pairing.ChatId, part, null, ct);
            if (result.Outcome != "Confirmed")
                return new(result.Outcome == "Rejected" && sent == 0 ? DeliveryOutcome.Failed : DeliveryOutcome.Uncertain, result.Reason);
            sent++;
        }
        return new(DeliveryOutcome.Delivered);
    }

    // Telegram provides no client idempotency key and the trigger claim is the durable send fence.
    public Task<DeliveryCheck> CheckAsync(Guid householdId, string deliveryKey, PublicationAudience audience, CancellationToken cancellationToken) =>
        Task.FromResult(DeliveryCheck.Unknown);
}
