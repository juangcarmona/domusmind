namespace DomusMind.Contracts.Setup;

public sealed record InitializeSystemRequest(
    string Email,
    string? Password = null,
    string? DisplayName = null);
