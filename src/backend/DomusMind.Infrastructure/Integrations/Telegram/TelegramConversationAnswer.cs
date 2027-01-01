using System.Data.Common;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Platform.Contracts;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed class TelegramConversationAnswer(TelegramAudienceContext context, IHouseholdReader household,
    TimeProvider clock, ITelegramPublicLinks links, ITelegramPlanningWork? work = null, TelegramConversationTools? tools = null,
    IFamilyAgentNames? names = null, TelegramAssignmentConversation? assignments = null, TelegramConversationMemory? memory = null)
{
    internal async Task<TelegramProducedAnswer?> ProduceAsync(TelegramExecutionRecord row, AuthorizedTelegramRead access, string original, CancellationToken ct)
    {
        var settings = await household.GetSettingsAsync(row.FamilyId, ct);
        var zone = settings?.TimeZoneId is { } zoneId && TimeZoneInfo.TryFindSystemTimeZoneById(zoneId, out var configured)
            ? configured : access.Scope.TimeZone;
        var local = TimeZoneInfo.ConvertTime(clock.GetUtcNow(), zone);
        var language = settings?.PrimaryLanguageCode ?? "en";
        if (row.FamilyPromptId is { } assignmentOrigin && original == TelegramFamilyInteraction.ConfirmAgendaAssignment)
            return assignments is null ? null : await assignments.ConfirmAsync(row, access, assignmentOrigin, ct);
        if (row.FamilyPromptId is { } prompt && tools is not null && !await tools.IsFamilyPromptAsync(prompt, ct))
            return await tools.ConfirmHomeAsync(row, original, ct);
        if (TelegramDirectCommands.Parse(original, access.Pairing.BotUsername) is { } command)
        {
            if (!access.Scope.Allows(TelegramDirectCommands.Capability(command)))
                return new([language == "es" ? "Esta consulta no está autorizada para el grupo." :
                    "This read is outside the group's permitted scope."], "DomusMind");
            var day = DateOnly.FromDateTime(local.DateTime).AddDays(command == TelegramDirectCommand.Tomorrow ? 1 : 0);
            var question = new TelegramQuestion(TelegramDirectCommands.Capability(command), day, day, false, false, null,
                PersonalCalendars: TelegramPersonalCalendars.BusyTime);
            try
            {
                var projection = await context.ReadAsync(access, question, ct);
                var agenda = command != TelegramDirectCommand.Lists;
                var text = agenda ? TelegramAnswerText.RenderAgendaDay(projection) : TelegramAnswerText.Render(projection);
                var path = agenda ? FormattableString.Invariant($"agenda?date={day:yyyy-MM-dd}") : "lists";
                var link = links.InboxCaptureUrl is { } url ? new Uri(new Uri(url), path).AbsoluteUri : null;
                if (link is not null && (agenda || projection.Truncated))
                    text += agenda ? $"\nAbrir Agenda: {link}" : $"\nAbrir Listas: {link}";
                return new(TelegramAnswerText.Parts($"{access.RequesterName} · DomusMind · consulta directa", text, link), "DomusMind",
                    ToolEvidence: [TelegramConversationTools.SharedEvidence(question, projection)]);
            }
            catch (Exception error) when (error is TelegramOperationException or TimeoutException
                || error is DbException { IsTransient: true }
                || error is InvalidOperationException { InnerException: TimeoutException or DbException { IsTransient: true } })
            {
                return new([command == TelegramDirectCommand.Lists ? "Las listas no están disponibles en este momento."
                    : "La Agenda no está disponible en este momento."], "DomusMind");
            }
        }
        if (access.Grant.AllowInference && work is not null)
        {
            var exchange = memory is null ? null : await memory.HistoryAsync(row, ct);
            var input = new TelegramPlanningInput(new(row.Id, row.FamilyId, row.PairingId),
                original, local, zone.Id, language, access.RequesterName,
                exchange?.Turns ?? [], exchange?.GroupMessagesSinceExchange == true);
            if (await work.InterpretWithFactsAsync(input, ct) is { } result)
            {
                var requiresHistory = exchange is { Turns.Count: > 0 } or { GroupMessagesSinceExchange: true };
                var displayName = names is null ? null : await names.FindAsync(row.FamilyId, "owl", ct);
                var signature = TelegramAnswerText.SingleLine(displayName ?? "Owl");
                var copy = TelegramConversationText.In(language);
                var lookedBack = result.ToolEvidence?.Any(e => e.Tool == TelegramToolNames.ReadRecentMessages) == true;
                var disclosure = lookedBack ? $"\n{copy.UsedRecentMessages}" : "";
                TelegramProducedAnswer Sign(TelegramProducedAnswer answer) => answer with
                {
                    Parts = answer.Parts.Select(part => $"{signature}\n{part}{disclosure}").ToArray(),
                    FormatText = true,
                    // An already applied batch is reported from the committed list and its Undo record.
                    RequiresHistory = requiresHistory && answer is not { ShoppingEvidence.Count: > 0, OfferExpiresAtUtc: null },
                };
                if (assignments is not null && result.ToolEvidence?.SingleOrDefault(e => e.Tool == "assignment-preview") is { } assignment)
                    return await assignments.RenderAsync(row, assignment, ct) is { } preview
                        ? preview with { RequiresHistory = requiresHistory } : null;

                var clarification = result.ToolEvidence?.SingleOrDefault(e => e.Tool == TelegramToolNames.AskClarification);
                var evidence = result.ToolEvidence?.Where(e => e != clarification).ToArray();
                var offer = result.ToolEvidence?.SingleOrDefault(evidence => evidence.Tool is
                    TelegramToolNames.OfferPlan or TelegramToolNames.OfferShopping or ToolNames.OfferHomeAction);
                if (offer is not null)
                    return tools is not null && await tools.PrepareAsync(row, offer, copy, language, showFirst: lookedBack, ct) is { } prepared
                        ? Sign(prepared.Answer with
                        {
                            FamilyActionRevision = prepared.FamilyActionRevision,
                            ConversationGrantId = row.GrantId,
                            FactEvidence = result.FactEvidence,
                            // An applied change makes earlier reads of the lists old. Its answer tells only the change.
                            ToolEvidence = prepared.Answer is { ShoppingEvidence.Count: > 0, OfferExpiresAtUtc: null } ? null
                                : (result.ToolEvidence ?? []).Where(evidence => evidence != offer)
                                    .Concat(prepared.Answer.ToolEvidence ?? []).ToArray(),
                        })
                        : Sign(new([copy.ActionUnavailable], "DomusMind"));
                var text = clarification?.Data.GetString() ?? result.Plan?.Trim() ?? "";
                if (string.IsNullOrWhiteSpace(text)) return Unavailable(row, access, language);
                // Recognize a single plain question when a model answers without calling the tool.
                var forceReply = text is { Length: <= 240 } && text[^1] == '?'
                    && text.Count(character => character == '?') == 1 && !text.Any(char.IsControl);
                var attribution = signature + (access.RequesterName is { } requester ? $" · {TelegramAnswerText.SingleLine(requester)}" : "");
                return new(TelegramAnswerText.Parts(attribution, text + disclosure, null), "Owl",
                    FactEvidence: result.FactEvidence, ToolEvidence: evidence, ForceReply: forceReply, FormatText: true, RequiresHistory: requiresHistory);
            }
        }

        return Unavailable(row, access, language);
    }

    private static TelegramProducedAnswer Unavailable(TelegramExecutionRecord row, AuthorizedTelegramRead access, string language)
    {
        var spanish = language == "es";
        var controls = new List<TelegramInlineButton>();
        if (access.Scope.Allows("Agenda"))
            controls.AddRange([Shortcut(spanish ? "Agenda de hoy" : "Today’s Agenda", "t"),
                Shortcut(spanish ? "Agenda de mañana" : "Tomorrow’s Agenda", "n")]);
        if (access.Scope.Allows("Lists")) controls.Add(Shortcut(spanish ? "Listas compartidas" : "Shared lists", "l"));
        return new([spanish ? "Ahora no puedo interpretar el mensaje." : "I can’t interpret that message right now."],
            "DomusMind", Buttons: controls.Count > 0 ? controls : null);

        TelegramInlineButton Shortcut(string label, string code) => new(label, CallbackData: $"rd:{row.Id:N}{code}");
    }
}
