using System.Text.Json;
using System.Text.Json.Serialization;
using DomusMind.Modules.Platform.Contracts;

namespace DomusMind.Application.Features.Chats.Telegram;

/// <summary>Local, tool-free interpretation of a reading. The model cannot select an actor, grant, device action or audience.</summary>
public sealed class TelegramHomeInterpreter(ITelegramPlanningWork work)
{
    private static readonly JsonSerializerOptions Wire = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false,
    };

    internal static bool MayInterpret(TelegramQuestion question) =>
        !question.IsAction && !question.NeedsInference && !question.RequestsHerd
        && (question.Capability is null || question.PropertiesOnly);

    internal async Task<TelegramHomeRequest.Read?> InterpretAsync(Guid execution, AuthorizedTelegramRead access, string original,
        string language, CancellationToken cancellationToken)
    {
        if (!access.Grant.AllowInference || access.RequesterUserId is null ||
            !TelegramFamilyIntentParser.BoundedText(original, 2048))
            return null;

        var scope = new TelegramPlanningScope(execution, access.Pairing.FamilyId, access.Pairing.Id, TelegramPlanningPurpose.HomeRead);
        var text = await work.InterpretAsync(new TelegramPlanningInput(scope, original, null, ["home.read"],
            HasCurrentShoppingList: false, LanguageCode: language), cancellationToken);
        if (text is null) return null;

        try
        {
            var reply = JsonSerializer.Deserialize<Reply>(text, Wire);
            if (reply is not { Status: "proposed", Kind: "home.read", Arguments: { } args }
                || !TelegramFamilyIntentParser.BoundedText(args.Room, 200)
                || !TelegramFamilyIntentParser.BoundedText(args.Kind, 100)
                || args.Kind.Equals("camera", StringComparison.OrdinalIgnoreCase)
                || args.Home is not null && !TelegramFamilyIntentParser.BoundedText(args.Home, 200))
                return null;

            return new TelegramHomeRequest.Read(args.Room.Trim(), args.Kind.Trim(), args.Home?.Trim());
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed record Reply(string Status, string? Kind, Arguments? Arguments);
    private sealed record Arguments(string Room, string Kind, string? Home);
}
