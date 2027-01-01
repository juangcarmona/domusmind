namespace DomusMind.Modules.Family.Contracts;

public enum FamilyErrorCode
{
    FamilyNotFound,
    AccessDenied,
    MemberAlreadyExists,
    MemberNotFound,
    InvalidInput,
    FamilyAlreadyExists,
    TimeZoneAlreadyConfigured,
    PetConversionRestricted,
}

public sealed class FamilyException : Exception
{
    public FamilyErrorCode Code { get; }

    public FamilyException(FamilyErrorCode code, string message) : base(message)
    {
        Code = code;
    }
}
