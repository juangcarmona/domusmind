using DomusMind.Modules.Operation.Contracts;

namespace DomusMind.Infrastructure.Integrations.Telegram;

internal static class TelegramHomeAnswers
{
    internal static string RenderOffer(HomeOfferAnswer answer) => answer.Status switch
    {
        HomeOfferStatus.SecurityOnlyInWebChats or HomeOfferStatus.SecurityOnlyForAdults =>
            "Security devices can only be used by adults from Chats in the web app. Nothing has been sent.",
        HomeOfferStatus.ActionConsentRequired =>
            "Un administrador debe revisar el acceso de la vivienda en DomusMind → Casas → la casa → Gestionar casa. No se ha enviado ninguna orden.",
        HomeOfferStatus.Ambiguous => "More than one device matches. Name the home, for example: \"turn off the living room light at the main house\". Nothing has been sent.",
        _ => "That is not available. If it is new, a manager has to classify it before anyone can use it. Nothing has been sent.",
    };

    internal static string RenderDecision(HomeConfirmAnswer answer) =>
        answer.Targets is { Count: > 0 } targets
            ? string.Join('\n', targets.Select(target => $"{target.Target}: {RenderTarget(target)}"))
            : answer.Status switch
    {
        HomeConfirmStatus.Done when answer.Reported is { } r =>
            $"Action confirmed.\nThe device reports: {r.Value} ({r.ObservedAt.ToUniversalTime():yyyy-MM-dd HH:mm} UTC).",
        HomeConfirmStatus.ResultUnknown =>
            "The command was sent once. The result is unknown: the device did not report the new state"
            + (answer.Reported is { } r2 ? $" (it still reports {r2.Value})" : "") + ". It will not be sent again.",
        HomeConfirmStatus.NotSent => "Nothing was sent. The home could not be reached, refused it, or what you may do changed.",
        HomeConfirmStatus.OfferChanged => "La acción cambió desde que se preparó. No se ha enviado nada. Pide la acción de nuevo.",
        HomeConfirmStatus.AlreadyUsed => "That action was already confirmed. Nothing was sent now.",
        HomeConfirmStatus.Cancelled => "The action was cancelled. Nothing was sent.",
        _ => "That action is not valid. It may be expired, cancelled, or not yours to confirm.",
    };

    private static string RenderTarget(HomeTargetOutcome target) => target.Status switch
    {
        HomeConfirmStatus.Done when target.Reported is { } report =>
            $"el equipo informa {report.Value} ({report.ObservedAt.UtcDateTime:HH:mm} UTC).",
        HomeConfirmStatus.NotSent => "orden no enviada.",
        _ => "resultado desconocido. La orden no se repetirá.",
    };
}
