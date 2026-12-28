using System.Text.Json;
using DomusMind.Agents.Contracts;

namespace DomusMind.Modules.Platform.Skills;

/// <summary>
/// The JSON stored for skill work and read by the agents host. The switch is never stored: the claim reads it, so the host sees the
/// operator's current choice and no queued item can carry an old one. The payload holds skill text and is never logged.
/// </summary>
internal static class SkillWorkPayload
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static string Create(SkillWorkInput input) => JsonSerializer.Serialize(input with { AutoActivation = false }, Json);

    public static string InputFor(string payloadJson, bool autoActivation) =>
        JsonSerializer.Serialize(Read(payloadJson) with { AutoActivation = autoActivation }, Json);

    public static SkillWorkInput Read(string payloadJson) =>
        JsonSerializer.Deserialize<SkillWorkInput>(payloadJson, Json) ?? throw new JsonException("Empty skill work.");
}
