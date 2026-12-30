using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Agents.Host.Core;

namespace DomusMind.Agents.Host.Running;

internal static partial class ToolSet
{
    private static string OfferText(ToolCall<HomeActionToolResponse> call)
    {
        if (Refusal(call) is { } refusal) return refusal;
        var r = call.Value!;
        return r.Status switch
        {
            "Offered" => $"Prepared, not done: \"{r.Description}\". The member sees it in Chats and must confirm it there before it is sent, valid until {r.ExpiresAt:u}. Tell them it is waiting for their confirmation. You cannot confirm it.",
            "Ambiguous" => "More than one device matches. Ask the member which one.",
            "SecurityOnlyForAdults" => "Security devices can only be used by adults. Say so and do nothing else.",
            "SecurityOnlyInWebChats" => "Security devices can only be used from Chats in the web app. Say so.",
            _ => "That device is not available to you. Say so in your answer.",
        };
    }

    private static string ReferenceText(ToolCall<HomeReferenceToolResponse> call) =>
        Refusal(call) ?? JsonSerializer.Serialize(call.Value, JsonSerializerOptions.Web);

    private static string HomeText(ToolCall<HomeReadToolResponse> call)
    {
        if (Refusal(call) is { } refusal) return refusal;
        var result = call.Value!;
        return result.Outcome switch
        {
            "Available" when result.Reading is { } r =>
                $"{r.Room} {r.Kind}: {r.Value}{(string.IsNullOrEmpty(r.Unit) ? "" : " " + r.Unit)}. Home: {r.Home}. Source: {r.Source}. Reported {r.ObservedAt:u}, {r.AgeSeconds / 60} minutes before this answer.",
            "Ambiguous" => $"More than one home matches. Ask the member which one: {string.Join(", ", result.Homes ?? [])}.",
            _ when result.Reason == "Unreachable" => "The home cannot be reached, so the answer is unknown. Presence is unknown, not nobody. Say so.",
            _ => "That is not available. Say so; do not guess or give another source.",
        };
    }

}
