using System.Text.Json;

namespace DomusMind.Agents.Contracts;

public sealed record TelegramToolCall(string Name, JsonElement Arguments);
public sealed record TelegramToolResponse(string Output);

public static class TelegramToolNames
{
    public const string Invoke = "invoke_telegram_tool";
    public const string AskClarification = "ask_clarification";
    public const string ReadRecentMessages = "read_recent_messages";
    public const string ReadTasks = "read_tasks";
    public const string ReadAreas = "read_areas";
    public const string ReadAssets = "read_assets";
    public const string ReadSharedLists = "read_shared_lists";
    public const string OfferAgendaAssignment = "offer_agenda_assignment";
    public const string OfferPlan = "offer_plan";
    public const string OfferShopping = "offer_shopping";
}

public sealed record TelegramDayRange(DateOnly? From, DateOnly? To, bool Mine = false);
public sealed record TelegramPlanOffer(string Title, DateOnly? Date, TimeOnly? Time,
    Guid? ReplacesPendingPlan = null, string[]? Participants = null, string? Operation = null,
    DateOnly? OriginalDate = null, TimeOnly? OriginalTime = null, bool SameTime = false, DateOnly? EndDate = null, TimeOnly? EndTime = null);
public sealed record TelegramShoppingOffer(string Operation, string? List, IReadOnlyList<TelegramShoppingItem>? Items, bool? Purchased);
public sealed record TelegramShoppingItem(string Name, string? Quantity, string? Note);

public sealed record TelegramRoutineSchedule(int[] Days, string AtLocal);
