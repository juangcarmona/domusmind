using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Modules.ModelGateway.Contracts;

namespace DomusMind.Infrastructure.Tests.Telegram;

internal sealed class FakeTelegramLinks : ITelegramPublicLinks
{ public string? InboxCaptureUrl => "http://domusmind.fixture.invalid/inbox"; }
internal sealed class FakeModelsInUse : IModelsInUse
{
    public IReadOnlyList<ModelInUse> Models { get; set; } = [new("Synthetic", "synthetic-model", IsLocal: true)];
    public IReadOnlyList<ModelInUse> List() => Models;
}
internal sealed class FakeTelegramMessages : ITelegramMessages
{
    private readonly HashSet<(long ChatId, long MessageId)> _sentIds = [];
    public List<(long ChatId, string Text, long? Reply)> Sent { get; } = [];
    public List<(long MessageId, IReadOnlyList<TelegramInlineButton> Buttons)> Keyboards { get; } = [];
    public List<string> AcknowledgedCallbacks { get; } = [];
    public List<(long ChatId, long MessageId)> RemovedKeyboards { get; } = [];
    public bool LoseKeyboardEditAcknowledgement { get; set; }
    public Task AnswerCallbackAsync(string id, CancellationToken ct)
    { lock (AcknowledgedCallbacks) AcknowledgedCallbacks.Add(id); return Task.CompletedTask; }
    public Task RemoveButtonsAsync(long chatId, long messageId, CancellationToken ct)
    {
        RemovedKeyboards.Add((chatId, messageId));
        if (LoseKeyboardEditAcknowledgement) throw new TelegramTransportUnavailableException();
        return Task.CompletedTask;
    }
    public async Task<TelegramSendResult> SendWithButtonsAsync(long chatId, string text, long? replyToMessageId,
        IReadOnlyList<TelegramInlineButton> buttons, CancellationToken ct)
    {
        var outcome = await SendPlainAsync(chatId, text, replyToMessageId, ct);
        if (outcome is { Outcome: "Confirmed", MessageId: { } id })
            Keyboards.Add((id, buttons));
        return outcome;
    }
    public TelegramSendResult Result { get; set; } = new("Confirmed", "telegram_accepted", 7001);
    public Func<Task>? DuringSend { get; set; }
    public bool Crash { get; set; }
    public async Task<TelegramSendResult> SendPlainAsync(long chatId, string text, long? replyToMessageId, CancellationToken ct)
    {
        Sent.Add((chatId, text, replyToMessageId));
        if (DuringSend is not null) await DuringSend();
        if (Crash) throw new InvalidOperationException("Synthetic process interruption.");
        var outcome = Result;
        if (outcome is not { Outcome: "Confirmed", MessageId: { } id }) return outcome;
        lock (_sentIds)
            while (!_sentIds.Add((chatId, id))) id++;
        return outcome with { MessageId = id };
    }
}
