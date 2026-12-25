namespace DomusMind.Modules.Calendar.Contracts;

public sealed record MemberAgendaResponse(
    Guid MemberId,
    string Mode,
    DateTime WindowStartUtc,
    DateTime WindowEndUtc,
    IReadOnlyCollection<MemberAgendaItem> Items);
