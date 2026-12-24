namespace DomusMind.Modules.Knowledge.Memory;

internal enum Failure
{
    None,
    Invalid,
    NotFound,
    Conflict,
    Forbidden,
    NoActor,
    Unavailable,
}

/// <summary>The result of a memory or handoff operation: a value, or a failure with a stable code the endpoints map to a status.</summary>
internal readonly record struct Outcome<T>(T? Value, Failure Failure, string? Code)
{
    public bool IsOk => Failure == Failure.None;

    public static Outcome<T> Ok(T value) => new(value, Failure.None, null);

    public static Outcome<T> Fail(Failure failure, string code) => new(default, failure, code);
}
