namespace DomusMind.Modules.Lists.Contracts;

/// <summary>The time zone of a household. Lists needs it to know which day it is there.</summary>
public interface IListTimeZoneReader
{
    /// <summary>The IANA zone that a manager confirmed, or null.</summary>
    Task<string?> GetTimeZoneIdAsync(Guid familyId, CancellationToken cancellationToken);
}
