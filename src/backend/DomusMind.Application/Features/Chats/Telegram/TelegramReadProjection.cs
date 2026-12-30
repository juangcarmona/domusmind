namespace DomusMind.Application.Features.Chats.Telegram;

public sealed record TelegramReadRow(Guid ResourceId, string Kind, string Title, DateOnly? Date = null,
    TimeOnly? Time = null, DateOnly? EndDate = null, TimeOnly? EndTime = null, string? Parent = null,
    bool? Checked = null, Guid? PersonId = null, string? PersonName = null, string? Quantity = null, string? Category = null)
{
    /// <summary>The kind of a row that comes from the connected calendar of a member.</summary>
    public const string CalendarKind = "Calendario personal";
}
public sealed record TelegramReadProjection(string Capability, DateOnly From, DateOnly To,
    string TimeZone, IReadOnlyList<TelegramReadRow> Rows, bool Truncated, string Coverage);
