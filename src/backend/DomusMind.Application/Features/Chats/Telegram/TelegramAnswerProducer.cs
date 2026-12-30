using DomusMind.Modules.Platform.Contracts;
using System.Data.Common;
using System.Text.RegularExpressions;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Modules.Chats.Contracts;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Operation.Contracts;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed record TelegramSpecialistProvenance(string Source, string ExecutionId, string Model);

public sealed record TelegramProducedAnswer(IReadOnlyList<string> Parts, string Producer,
    Guid? TargetId = null, string? Model = null, bool FallbackOccurred = false, IReadOnlyList<GroupDocumentEvidence>? DocumentEvidence = null,
    TelegramSpecialistProvenance? Specialist = null,
    IReadOnlyList<TelegramShoppingEvidence>? ShoppingEvidence = null, DateTime? OfferExpiresAtUtc = null,
    bool IsFamilyTimePrompt = false, TelegramAgendaActionEvidence? AgendaActionEvidence = null, IReadOnlyList<TelegramInlineButton>? Buttons = null, TelegramOwlCompletion? Owl = null,
    IReadOnlyList<HomeReadRevision>? HomeDisclosure = null, IReadOnlyList<RememberedFactVersion>? FactEvidence = null);

public sealed class TelegramAnswerProducer(TelegramAudienceContext context, IChatAssistant assistant,
    ITelegramPublicLinks links, TimeProvider clock, TelegramHerdSpecialist? herd = null, IHomeConversations? homes = null, IHomeActions? homeActions = null,
    TelegramHomeInterpreter? homeInterpreter = null, IHouseholdReader? household = null)
{
    public Task<TelegramProducedAnswer> ProduceAsync(AuthorizedTelegramRead authorization, string original, CancellationToken ct, Guid? executionId = null) =>
        ProduceAsync(authorization, original, TelegramQuestion.Parse(original, authorization.Scope.TimeZone, clock.GetUtcNow()), ct, executionId);

    public async Task<TelegramProducedAnswer> ProduceAsync(AuthorizedTelegramRead authorization, string original,
        TelegramQuestion question, CancellationToken ct, Guid? executionId = null)
    {
        var requester = authorization.RequesterName ?? "Consulta de grupo";
        TelegramProducedAnswer Direct(string text, string producer = "DomusMind · consulta directa",
            string? readUrl = null, string readLabel = "Abrir Agenda", bool appendLink = true) =>
            new(TelegramAnswerText.Parts(requester + " · " + producer,
                readUrl is null || !appendLink ? text : text + $"\n{readLabel}: {readUrl}", readUrl ?? AppReadUrl,
                readUrl is null ? "Consulta DomusMind" : readLabel), producer);
        // Opening a home is the consent for reading it (BR-HOME-ACCESS), so a home question needs no read capability; it still needs
        // the verified audience, a bound member and a current grant, which authorized this call.
        if (homes is not null)
        {
            var homeRequest = TelegramHomeRequest.Parse(original, homeActions is not null);
            var useInterpreter = homeRequest is null && homeInterpreter is not null && executionId.HasValue
                && authorization.Grant.AllowInference && TelegramHomeInterpreter.MayInterpret(question);
            if (homeRequest is not null || useInterpreter)
            {
                var language = household is null ? "en"
                    : (await household.GetSettingsAsync(authorization.Pairing.FamilyId, ct))?.PrimaryLanguageCode ?? "en";
                if (useInterpreter)
                    homeRequest = await homeInterpreter!.InterpretAsync(executionId!.Value, authorization, original, language, ct);
                if (homeRequest is not null)
                {
                    var (text, disclosure) = await new TelegramHomeAnswers(homes, homeActions).AnswerAsync(authorization, homeRequest, ct, language);
                    return Direct(text, language == "es" ? "DomusMind · Hogar" : "DomusMind · home", appendLink: false)
                        with { HomeDisclosure = disclosure };
                }
            }
        }
        if (question.IsAction) return Direct(ActionUnavailable);
        if (question.Clarification is not null) return Direct(question.Clarification);
        if (question.Capability is null || !authorization.Scope.Allows(question.Capability))
            return Direct("Esta capacidad no está autorizada para el grupo. Pide a una persona gestora que revise el alcance en DomusMind.");
        if (question.NeedsInference && !question.RequestsHerd && !authorization.Grant.AllowInference)
            return Direct("Este permiso sólo permite consultas directas. Pregunta por Agenda, Tareas, Listas compartidas o Áreas; la inferencia necesita autorización explícita.");
        var agendaDay = question.Capability == "Agenda" && question.From == question.To && (!question.NeedsInference || question.RequestsHerd);
        var agendaUrl = agendaDay ? AppSectionUrl(FormattableString.Invariant($"agenda?date={question.From:yyyy-MM-dd}")) : null;
        TelegramReadProjection projection;
        try { projection = await context.ReadAsync(authorization, question, ct); }
        catch (Exception error) when (agendaDay && (error is TelegramOperationException or TimeoutException
            || error is DbException { IsTransient: true }
            || error is InvalidOperationException { InnerException: TimeoutException or DbException { IsTransient: true } }))
        {
            return Direct("La Agenda no está disponible en este momento.", readUrl: agendaUrl);
        }
        catch (TelegramOperationException) { return Direct("Acota los recursos y un intervalo válido de hasta 31 días para esta zona horaria."); }
        if (question.RequestsHerd)
        {
            var selected = herd is null ? null : await herd.SelectAsync(authorization, question, projection, original, ct);
            if (selected is not null)
                return new(TelegramAnswerText.Parts(requester + " · " + selected.Producer + " · " + selected.Model,
                    selected.Text, agendaUrl ?? AppReadUrl), TelegramHerdSpecialist.Producer, Model: selected.Model,
                    Specialist: new(selected.Source, selected.ExecutionId, selected.Model));
            var direct = agendaDay ? TelegramAnswerText.RenderAgendaDay(projection)
                : question.PendingShopping ? TelegramAnswerText.RenderPendingShopping(projection) : TelegramAnswerText.Render(projection);
            return Direct("Vista directa de DomusMind. La consulta a Shepherd no está disponible.\n" + direct,
                readUrl: agendaUrl);
        }
        if (agendaDay) return Direct(TelegramAnswerText.RenderAgendaDay(projection), readUrl: agendaUrl);
        if (question.Capability == "Assets" && !question.NeedsInference)
            return Direct(TelegramAnswerText.RenderAssets(projection, question.PropertiesOnly),
                readUrl: AppSectionUrl("assets"), readLabel: "Abrir Mis cosas", appendLink: projection.Truncated);
        if (question.Capability == "Lists" && !question.NeedsInference)
            return Direct(question.PendingShopping ? TelegramAnswerText.RenderPendingShopping(projection)
                    : question.ListCatalog ? TelegramAnswerText.RenderListCatalog(projection) : TelegramAnswerText.Render(projection),
                readUrl: AppSectionUrl("lists"), readLabel: "Abrir Listas", appendLink: projection.Truncated);
        if (!question.NeedsInference) return Direct(TelegramAnswerText.Render(projection));
        try
        {
            var result = await assistant.CompleteAsync(authorization.Pairing.FamilyId,
                new(original, [], TelegramAnswerText.Context(projection), false, authorization.RouteFingerprint), ct);
            var target = authorization.Route.Targets.SingleOrDefault(x => x.Id == result.TargetId);
            if (target is null || target.Model != result.Model || target.Name != result.ProviderName || target.Hosting != result.Hosting)
                throw new ChatAssistantUnavailableException("Effective provider attribution is unavailable.");
            if (result.Completion.Proposal is not null || ClaimsChange(result.Completion.Answer)) return Direct(ActionUnavailable);
            var producer = $"DomusMind · {target.Name} · {target.Model}" + (result.FallbackOccurred ? " · proveedor alternativo" : "");
            var text = result.Completion.Answer + (projection.Truncated ? "\nEl contexto está limitado; acota la consulta para más resultados." : "");
            return new(TelegramAnswerText.Parts(requester + " · " + producer, text, AppReadUrl), producer, target.Id, target.Model, result.FallbackOccurred);
        }
        catch (ChatAssistantUnavailableException)
        { return Direct("El proveedor configurado no está disponible. Prueba una consulta directa de Agenda, Tareas, Listas compartidas o Áreas.", "DomusMind · proveedor no disponible"); }
        catch (TelegramOperationException)
        { return Direct("El contexto es demasiado extenso. Acota la consulta."); }
    }
    private string? AppReadUrl => links.InboxCaptureUrl is { } url ? new Uri(new Uri(url), ".").AbsoluteUri : null;
    private string? AppSectionUrl(string path) => AppReadUrl is { } url ? new Uri(new Uri(url), path).AbsoluteUri : null;
    private const string ActionUnavailable = "No pude realizar ese cambio desde Telegram. No se ha guardado ningún cambio.";
    private static bool ClaimsChange(string text) => Regex.IsMatch(text,
        @"\b(he|hemos) (creado|añadido|actualizado|cambiado|borrado|eliminado|asignado|programado|completado)\b|\b(i|we) (have )?(created|updated|deleted|added|scheduled|completed)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
}
