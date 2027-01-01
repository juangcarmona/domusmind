using System.Text.Json;
using System.Text.Json.Serialization;

namespace DomusMind.Domain.Tasks;

/// <summary>A change keyed by the original day. An approval can stand alone without moving the slot.</summary>
internal sealed record RoutineException(DateOnly OriginalDate, DateOnly? ReplacementDate = null, TimeOnly? ReplacementTime = null)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool AtItsOwnTime { get; init; }

    internal bool IsSkipped => ReplacementDate is null && !AtItsOwnTime;
    internal DateOnly EffectiveDate => ReplacementDate ?? OriginalDate;

    // The JSONB concurrency token must round-trip both a missing legacy key and an explicit null.
    [JsonPropertyName("ReplacementEndTime")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public JsonElement EndTimeValue { get; init; }

    [JsonIgnore]
    internal TimeOnly? ReplacementEndTime => EndTimeValue.ValueKind == JsonValueKind.String
        ? EndTimeValue.Deserialize<TimeOnly>() : null;

    internal static RoutineException Move(DateOnly original, DateOnly destination, TimeOnly? time, TimeOnly? endTime) =>
        new(original, destination, time) { EndTimeValue = JsonSerializer.SerializeToElement(endTime) };
}
