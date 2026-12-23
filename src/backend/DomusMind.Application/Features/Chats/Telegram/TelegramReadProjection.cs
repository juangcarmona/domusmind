namespace DomusMind.Application.Features.Chats.Telegram;

public sealed record TelegramReadRow(Guid ResourceId, string Kind, string Title, DateOnly? Date = null,
    TimeOnly? Time = null, DateOnly? EndDate = null, TimeOnly? EndTime = null, string? Parent = null,
    bool? Checked = null, Guid? PersonId = null, string? PersonName = null, string? Quantity = null, string? Category = null,
    IReadOnlyList<Guid>? People = null);
public sealed record TelegramReadProjection(string Capability, DateOnly From, DateOnly To,
    string TimeZone, IReadOnlyList<TelegramReadRow> Rows, bool Truncated, string Coverage)
{
    // Household Agenda only. An empty AskedPeople means the whole household.
    public IReadOnlyList<TelegramAgendaMember> People { get; init; } = [];
    public IReadOnlyList<Guid> AskedPeople { get; init; } = [];
    public IReadOnlyList<Guid> UnreadCalendars { get; init; } = [];
    public string? Clarification { get; init; }
}
