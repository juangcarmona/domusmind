using System.Text.Json;
using System.Text.Json.Nodes;

namespace DomusMind.Modules.Platform.Requests;

/// <summary>
/// The JSON stored for an "agent-request" work item. It holds the member's text and who asked; the agents host receives
/// only the text. The text is household content and is never logged (BR-HOUSEHOLD-CONTENT-PROCESSING).
/// </summary>
internal static class AgentRequestPayload
{
    public const string Kind = "agent-request";
    public const string DefaultAgent = Agents.AgentCatalogue.Owl;

    public static string Create(string text, Guid requestedBy, Guid familyId, bool skillImprovement = false, Guid? conversationId = null, bool disclosedChildConversation = false, bool homeSetupManager = false) =>
        new JsonObject
        {
            ["text"] = text,
            ["requestedBy"] = requestedBy.ToString("D"),
            ["familyId"] = familyId.ToString("D"),
            ["skillImprovement"] = skillImprovement,
            ["conversationId"] = conversationId?.ToString("D"),
            ["disclosedChildConversation"] = disclosedChildConversation,
            ["homeSetupManager"] = homeSetupManager,
        }.ToJsonString();

    public static Guid? ConversationIdOf(string payloadJson) =>
        Guid.TryParse(JsonNode.Parse(payloadJson)?["conversationId"]?.GetValue<string>(), out var id) ? id : null;

    public static bool IsAdultConversation(string payloadJson) =>
        ConversationIdOf(payloadJson) is not null &&
        JsonNode.Parse(payloadJson)?["disclosedChildConversation"]?.GetValue<bool>() == false;

    public static bool IsChildConversation(string payloadJson) =>
        ConversationIdOf(payloadJson) is not null &&
        JsonNode.Parse(payloadJson)?["disclosedChildConversation"]?.GetValue<bool>() == true;

    public static bool IsHomeSetupManager(string payloadJson) =>
        JsonNode.Parse(payloadJson)?["homeSetupManager"]?.GetValue<bool>() == true;

    public static string TextOf(string payloadJson) => JsonNode.Parse(payloadJson)?["text"]?.GetValue<string>() ?? string.Empty;

    public static bool IsSkillImprovement(string payloadJson) =>
        JsonNode.Parse(payloadJson)?["skillImprovement"]?.GetValue<bool>() == true;

    /// <summary>What the agent may see: the text, without the member or household identifiers.</summary>
    public static string InputFor(string payloadJson) =>
        new JsonObject { ["text"] = TextOf(payloadJson) }.ToJsonString();

    public static Guid? RequestedBy(string payloadJson) =>
        Guid.TryParse(JsonNode.Parse(payloadJson)?["requestedBy"]?.GetValue<string>(), out var id) ? id : null;

    public static Guid? FamilyIdOf(string payloadJson) =>
        Guid.TryParse(JsonNode.Parse(payloadJson)?["familyId"]?.GetValue<string>(), out var id) ? id : null;

    /// <summary>The answer text of a stored outcome, or null when there is none.</summary>
    public static string? AnswerOf(string? outcomeJson) =>
        outcomeJson is null ? null : JsonNode.Parse(outcomeJson)?["answer"]?.GetValue<string>();

    public static string Outcome(string answer, string? endpoint, string? kind) =>
        new JsonObject
        {
            ["answer"] = answer,
            ["answeredBy"] = endpoint is null || kind is null ? null : new JsonObject { ["endpoint"] = endpoint, ["kind"] = kind },
        }.ToJsonString(new JsonSerializerOptions());
}
