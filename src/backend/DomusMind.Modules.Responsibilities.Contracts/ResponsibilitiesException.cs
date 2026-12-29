namespace DomusMind.Modules.Responsibilities.Contracts;

public enum ResponsibilitiesErrorCode
{
    ResponsibilityDomainNotFound,
    AccessDenied,
    MemberNotFound,
    DuplicateSecondaryOwner,
    InvalidInput,
    AlreadyArchived,
    NotArchived,
}

public sealed class ResponsibilitiesException(ResponsibilitiesErrorCode code, string message) : Exception(message)
{
    public ResponsibilitiesErrorCode Code { get; } = code;
}
