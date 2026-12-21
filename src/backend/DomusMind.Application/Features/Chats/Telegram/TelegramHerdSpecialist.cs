using DomusMind.Application.Abstractions.Integrations.Herd;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class TelegramHerdSpecialist(IHerdFamilySynthesisClient? herd = null)
{
    public const string Producer = "Herd · Shepherd";

    public async Task<HerdFamilySynthesisResult?> SelectAsync(AuthorizedTelegramRead authorization,
        TelegramQuestion question, TelegramReadProjection projection, string original, CancellationToken ct)
    {
        if (herd is null || !authorization.AllowsHerd || projection.Rows.Count == 0) return null;
        var operation = question.Capability switch
        {
            "Agenda" when question.From == question.To => HerdFamilyOperation.Agenda,
            "Lists" => HerdFamilyOperation.Lists,
            _ => (HerdFamilyOperation?)null,
        };
        if (operation is null) return null;
        var agenda = operation == HerdFamilyOperation.Agenda;
        var rows = projection.Rows.Select(row => new HerdFamilyEvidenceRow(
            TelegramAnswerText.SingleLine(row.Title), agenda ? row.Time : null,
            agenda || row.Parent is null ? null : TelegramAnswerText.SingleLine(row.Parent),
            agenda ? null : row.Checked)).ToArray();
        return await herd.SynthesizeAsync(new(authorization.Pairing.FamilyId, authorization.Pairing.Id,
            operation.Value, agenda ? question.From : null, agenda ? projection.TimeZone : null,
            original, rows, projection.Truncated), ct);
    }
}
