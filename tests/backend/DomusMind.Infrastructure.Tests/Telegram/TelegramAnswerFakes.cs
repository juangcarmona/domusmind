using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Assistant;

namespace DomusMind.Infrastructure.Tests.Telegram;

internal sealed class FakeTelegramLinks : ITelegramPublicLinks
{ public string? InboxCaptureUrl => "http://node-home.fixture.invalid/inbox"; }
internal sealed class FakeTelegramRoutes : IAssistantProviderRouteStore
{
    public Guid FamilyId { get; set; }
    public IReadOnlyList<AssistantProviderTarget> Targets { get; set; } = [new(Guid.NewGuid(), "Synthetic", "Hosted",
        "OpenAICompatible", "https://provider.fixture.invalid/v1/chat/completions", "synthetic-model", null)];
    public Task<AssistantProviderRoute> GetAsync(Guid familyId, CancellationToken ct) => Task.FromResult(new AssistantProviderRoute(familyId, Targets, false));
    public Task<AssistantProviderRoute> ReplaceAsync(Guid familyId, IReadOnlyList<AssistantProviderTarget> targets, CancellationToken ct)
    { Targets = targets; return GetAsync(familyId, ct); }
}
internal sealed class FakeTelegramAssistant : IChatAssistant
{
    public FakeTelegramRoutes Routes { get; set; } = null!;
    public int Calls { get; private set; }
    public AssistantProviderRequest? Last { get; private set; }
    public string Answer { get; set; } = "Respuesta sintética fundada en los datos autorizados.";
    public bool Unavailable { get; set; }
    public bool Fallback { get; set; }
    public AssistantActionProposal? Proposal { get; set; }
    public Func<Task>? DuringProduction { get; set; }
    public async Task<AssistantProviderResult> CompleteAsync(Guid familyId, AssistantProviderRequest request, CancellationToken ct)
    {
        Calls++; Last = request;
        if (DuringProduction is not null) await DuringProduction();
        if (Unavailable) throw new ChatAssistantUnavailableException("Synthetic unavailable; never expose this fixture error.");
        var target = Routes.Targets[Fallback ? ^1 : 0];
        return new(new(Answer, Proposal), target.Name, target.Hosting,
            Fallback, target.Id, target.Model);
    }
}
internal sealed class FakeTelegramMessages : ITelegramMessages
{
    public List<(long ChatId, string Text, long? Reply)> Sent { get; } = [];
    public TelegramSendResult Result { get; set; } = new("Confirmed", "telegram_accepted", 7001);
    public Func<Task>? DuringSend { get; set; }
    public bool Crash { get; set; }
    public async Task<TelegramSendResult> SendPlainAsync(long chatId, string text, long? replyToMessageId, CancellationToken ct)
    {
        Sent.Add((chatId, text, replyToMessageId));
        if (DuringSend is not null) await DuringSend();
        if (Crash) throw new InvalidOperationException("Synthetic process interruption.");
        return Result;
    }
}
