using DomusMind.Application.Abstractions.Messaging;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class ObserveTelegramIdentityHandler(TelegramIdentityObservationPolicy observations)
    : ICommandHandler<ObserveTelegramIdentityCommand, bool>
{
    public async Task<bool> Handle(ObserveTelegramIdentityCommand command, CancellationToken ct)
    {
        var prepared = await observations.PrepareAsync(command, ct);
        return prepared is not null && await observations.CommitAsync(prepared, ct);
    }
}
