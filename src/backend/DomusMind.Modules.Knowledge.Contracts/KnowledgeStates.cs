namespace DomusMind.Modules.Knowledge.Contracts;

/// <summary>States of a knowledge source (ADR-0021, ADR-0027). Only a published source is searchable.</summary>
public static class KnowledgeSourceStates
{
    public const string Published = "published";
    public const string Withdrawn = "withdrawn";
    public const string Retired = "retired";
}

/// <summary>States of a memory entry. Memory is never authority: a proposal needs an accepted exact version.</summary>
public static class MemoryEntryStates
{
    public const string Proposal = "proposal";
    public const string Accepted = "accepted";
    public const string CheckAgain = "check_again";
}

/// <summary>States of a handoff. A handoff is sealed once; a correction makes a new version of the same handoff.</summary>
public static class HandoffStates
{
    public const string Sealed = "sealed";
}
