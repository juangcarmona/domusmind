namespace DomusMind.Modules.Platform.Contracts;

public sealed record ConfirmPersonalAgent(Guid Revision, bool AcknowledgedScope);
public sealed record PersonalAgentChatOption(Guid Id, string Name);
public sealed record PersonalAgentAvailability(Guid Revision, bool Enabled);
public sealed record NewPersonalAgentMessage(string? Text, Guid RequestId, Guid Revision);
public sealed record PersonalAgentMessageAccepted(Guid Id);
public sealed record PersonalAgentTurn(Guid Id, string Question, string Status, string? Answer);
public sealed record PersonalAgentChatView(Guid AgentId, Guid Revision, string Name, string Purpose, string State,
    bool CanConfirm, bool CanSend, bool CanSetAvailability, bool DisclosedToManagers, IReadOnlyList<PersonalAgentTurn> Turns, string? Portrait = null, IReadOnlyList<string>? Tools = null);
