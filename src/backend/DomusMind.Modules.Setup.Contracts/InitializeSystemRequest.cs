namespace DomusMind.Modules.Setup.Contracts;

public sealed record InitializeSystemRequest(
    string Email,
    string? Password = null,
    string? DisplayName = null);
