namespace DomusMind.Agents.Contracts;

/// <summary>The private work protocol. Its input contains only the definition and current question.</summary>
public static class PersonalAgentWork
{
    public const string Kind = "personal-agent-request";
}

public sealed record PersonalAgentInput(string Name, string Purpose, string Text, PersonalAgentCivilTime? CivilTime = null);
public sealed record PersonalAgentCivilTime(DateOnly Today, string TimeZone, string? FirstDayOfWeek);
