using DomusMind.Modules.Platform.Contracts;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Tests.Telegram;

internal sealed class TelegramFixtureConversation : ITelegramPlanningWork
{
    internal Func<TelegramPlanningInput, CancellationToken, Task<TelegramPlanningReply?>>? Script { get; set; }
    internal int Calls { get; private set; }

    internal void Register(IServiceCollection services) => services.AddSingleton<ITelegramPlanningWork>(this);

    public async Task<string?> InterpretAsync(TelegramPlanningInput input, CancellationToken ct) =>
        (await InterpretWithFactsAsync(input, ct))?.Plan;

    public Task<TelegramPlanningReply?> InterpretWithFactsAsync(TelegramPlanningInput input, CancellationToken ct)
    {
        Calls++;
        return Script?.Invoke(input, ct) ?? Task.FromResult<TelegramPlanningReply?>(new("Synthetic answer", []));
    }
}
