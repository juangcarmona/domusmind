namespace DomusMind.Modules.Platform.Contracts;

public sealed record GmailAuthorizationResponse(string AuthorizationUrl);
public sealed record ConnectGmailRequest(string? AuthorizationCode, string? State, string? RedirectUri);
public sealed record GmailMailboxResponse(Guid ConnectionId, string Address);
