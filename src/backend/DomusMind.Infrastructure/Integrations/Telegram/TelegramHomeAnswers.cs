using DomusMind.Modules.Operation.Contracts;

namespace DomusMind.Infrastructure.Integrations.Telegram;

internal static class TelegramHomeAnswers
{
    internal static string RenderOffer(HomeOfferAnswer answer) => answer.Status switch
    {
        HomeOfferStatus.Offered when answer.Offer is { } o =>
            $"{o.Description}. Nothing has been sent yet.\n" +
            $"To go ahead, write: @bot confirm home action {o.Code}\nTo drop it, write: @bot cancel home action {o.Code}\n" +
            $"Only you can confirm it, here in this group, until {o.ExpiresAt.ToUniversalTime():yyyy-MM-dd HH:mm} UTC.",
        HomeOfferStatus.SecurityOnlyInWebChats or HomeOfferStatus.SecurityOnlyForAdults =>
            "Security devices can only be used by adults from Chats in the web app. Nothing has been sent.",
        HomeOfferStatus.Ambiguous => "More than one device matches. Name the home, for example: \"turn off the living room light at the main house\". Nothing has been sent.",
        _ => "That is not available. If it is new, a manager has to classify it before anyone can use it. Nothing has been sent.",
    };

    internal static string RenderDecision(HomeConfirmAnswer answer) => answer.Status switch
    {
        HomeConfirmStatus.Done when answer.Reported is { } r =>
            $"Done: {answer.Description}.\nThe device reports: {r.Value} ({r.ObservedAt.ToUniversalTime():yyyy-MM-dd HH:mm} UTC).",
        HomeConfirmStatus.ResultUnknown =>
            $"Sent once: {answer.Description}. The result is unknown: the device did not report the new state"
            + (answer.Reported is { } r2 ? $" (it still reports {r2.Value})" : "") + ". It will not be sent again.",
        HomeConfirmStatus.NotSent => "Nothing was sent. The home could not be reached, refused it, or what you may do changed.",
        HomeConfirmStatus.AlreadyUsed => "That action was already confirmed. Nothing was sent now.",
        HomeConfirmStatus.Cancelled => $"The action was cancelled: {answer.Description}. Nothing was sent.",
        _ => "That action is not valid. It may be expired, cancelled, or not yours to confirm.",
    };
}
