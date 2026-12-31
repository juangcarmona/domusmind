using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Tests.Telegram;

internal sealed class TelegramFixtureConversation : ITelegramPlanningWork
{
    internal Func<TelegramPlanningInput, CancellationToken, Task<TelegramPlanningReply?>>? Script { get; set; }
    internal int Calls { get; private set; }

    /// <summary>The agent takes the details from the recent messages of the group. A small change is then shown before it is applied.</summary>
    internal bool FromGroupMessages { get; init; }

    internal void Register(IServiceCollection services) => services.AddSingleton<ITelegramPlanningWork>(this);

    internal void UseTool(TelegramDatabaseFixture fixture, string tool, object arguments, string? reply = null,
        Action<TelegramToolResult>? observe = null) =>
        Script = (input, ct) => RunToolAsync(fixture, input, tool, arguments, reply, observe, ct, FromGroupMessages);

    internal static async Task<TelegramPlanningReply?> RunToolAsync(TelegramDatabaseFixture fixture, TelegramPlanningInput input,
        string tool, object arguments, string? reply, Action<TelegramToolResult>? observe, CancellationToken ct, bool fromGroupMessages = false)
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        var tools = scope.ServiceProvider.GetRequiredService<ITelegramConversationTools>();
        Assert.Contains(tool, await tools.AllowedAsync(input.Scope, ct));
        var result = await tools.InvokeAsync(input.Scope, tool, JsonSerializer.SerializeToElement(arguments), ct);
        Assert.NotNull(result);
        observe?.Invoke(result);
        TelegramToolEvidence[] looked = fromGroupMessages ? [new(TelegramToolNames.ReadRecentMessages, JsonSerializer.SerializeToElement(true))] : [];
        return new(reply ?? result.Output, [], result.Evidence is { } evidence ? [.. looked, evidence] : looked);
    }

    internal void OfferShopping(TelegramDatabaseFixture fixture, string operation, string list, object[]? items = null, bool? purchased = null) =>
        UseTool(fixture, TelegramToolNames.OfferShopping, new { operation, list, items, purchased });

    internal void OfferPlan(TelegramDatabaseFixture fixture, string title, DateOnly date, TimeOnly time) =>
        UseTool(fixture, TelegramToolNames.OfferPlan, new { title, date, time });

    public async Task<string?> InterpretAsync(TelegramPlanningInput input, CancellationToken ct) =>
        (await InterpretWithFactsAsync(input, ct))?.Plan;

    public Task<TelegramPlanningReply?> InterpretWithFactsAsync(TelegramPlanningInput input, CancellationToken ct)
    {
        Calls++;
        return Script?.Invoke(input, ct) ?? Task.FromResult<TelegramPlanningReply?>(new("Synthetic answer", []));
    }
}
