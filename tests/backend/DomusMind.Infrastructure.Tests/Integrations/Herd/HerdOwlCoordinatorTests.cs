using System.Text.Json.Nodes;
using DomusMind.Application.Features.Chats.Telegram;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Tests.Integrations.Herd;

public sealed class HerdOwlCoordinatorTests
{
    [Fact]
    public async Task Published_animals_clock_choices_and_resource_refs_round_trip_over_mtls()
    {
        var golden = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Integrations", "Herd",
            "Fixtures", "herd-owl-context-v1.json")))!["examples"]!;
        var example = golden["create"]!;
        var request = example["request"]!;
        var expected = request.DeepClone();
        var response = example["response"]!.DeepClone();
        var acknowledgements = new List<Guid>();
        var name = new string('é', 200);
        await using var server = await HerdFamilyIntentLoopback.StartAsync(_ => throw new InvalidOperationException(),
            (operation, actual) =>
            {
                if (operation == "turn")
                {
                    Assert.True(JsonNode.DeepEquals(expected, actual));
                    return Task.FromResult(response.DeepClone());
                }

                Assert.Equal("ack", operation);
                Assert.Equal(name, actual["resource"]!["name"]!.GetValue<string>());
                acknowledgements.Add(actual["requestId"]!.GetValue<Guid>());
                var reply = golden["ack"]!["response"]!.DeepClone();
                reply["receiptId"] = actual["receiptId"]!.DeepClone();
                return Task.FromResult(reply);
            });
        var services = new ServiceCollection();
        var clock = new AdjustableTime(request["issuedAtUtc"]!.GetValue<DateTimeOffset>());
        services.AddSingleton<TimeProvider>(clock);
        server.Register(services, enableOwl: true);
        await using var provider = services.BuildServiceProvider();
        var owl = provider.GetRequiredService<ITelegramOwlCoordinator>();
        var actor = new TelegramOwlSubject(request["householdId"]!.GetValue<Guid>(),
            request["audience"]!["id"]!.GetValue<Guid>(), request["actorId"]!.GetValue<Guid>());
        var turnId = request["requestId"]!.GetValue<Guid>();
        var date = new DateOnly(2026, 12, 22);
        var allowed = request["allowedIntents"]!.AsArray().Select(i => i!.GetValue<string>()).ToArray();

        Assert.IsType<TelegramFamilyIntent.CreateShoppingList>((await Turn("Crea Navidad"))!.Intent);

        response["specialist"]!["parentExecutionId"] = new string('f', 32);
        Assert.Null(await Turn("Crea Navidad"));

        expected["text"] = "Añade ensayo a las8";
        response = golden["agenda"]!["response"]!.DeepClone();
        response["turnId"] = turnId;
        response["status"] = "clarify";
        response["proposal"] = null;
        response["reason"] = "ambiguous_time";
        response["clockChoices"] = new JsonArray("08:00", "20:00");
        Assert.IsType<TelegramFamilyIntent.ClarifyTime>((await Turn("Añade ensayo a las8"))!.Intent);
        response["clockChoices"] = new JsonArray("08:00", "21:00");
        Assert.Null(await Turn("Añade ensayo a las8"));

        expected["text"] = "Añade pan";
        response = golden["ambiguity"]!["response"]!.DeepClone();
        response["turnId"] = turnId;
        var examples = response["choices"]!.AsArray().Take(2).Select(item => item!.DeepClone()).ToArray();
        response["choices"] = new JsonArray(Enumerable.Range(0, 6).Select(i => examples[i % 2].DeepClone()).ToArray());
        var choices = (await Turn("Añade pan"))!.Choices;
        Assert.Equal(6, choices.Length);
        Assert.All(choices, choice => Assert.NotEqual(Guid.Empty, choice.ResourceId));

        var oldReceipt = Guid.NewGuid();
        expected["replyToReceiptId"] = oldReceipt;
        expected["text"] = "Añade pan a Navidad";
        var namedAfterRename = golden["explicitNameAfterRename"]!;
        response = namedAfterRename["response"]!.DeepClone();
        response["turnId"] = turnId;
        response["target"] = namedAfterRename["previousAssociation"]!.DeepClone();
        Assert.Null(await Turn("Añade pan a Navidad", oldReceipt));
        response["target"] = null;
        var explicitList = Assert.IsType<TelegramFamilyIntent.AddShoppingProducts>(
            (await Turn("Añade pan a Navidad", oldReceipt))!.Intent);
        Assert.Equal("Navidad", explicitList.ListName);
        expected["text"] = "Añade pan";
        response["status"] = "clarify";
        response["proposal"] = null;
        response["reason"] = "unknown_reply";
        var unknown = await Turn("Añade pan", oldReceipt);
        Assert.Equal("unknown_reply", unknown!.Reason);
        Assert.Null(unknown.Intent);

        expected.AsObject().Remove("replyToReceiptId");
        expected["text"] = "Volvamos a Navidad";
        response = golden["resumeExistingList"]!["response"]!.DeepClone();
        response["turnId"] = turnId;
        var bootstrap = await Turn("Volvamos a Navidad");
        Assert.Equal("Navidad", Assert.IsType<TelegramFamilyIntent.ResumeShopping>(bootstrap!.Intent).ListName);
        response["lookupListName"] = new string('x', 201);
        Assert.Null(await Turn("Volvamos a Navidad"));

        clock.Now = clock.Now.AddSeconds(65);
        var receiptId = Guid.NewGuid();
        var resourceId = Guid.NewGuid();
        Assert.True(await owl.AcknowledgeAsync(actor, turnId, receiptId, "applied", resourceId, name, default));
        Assert.True(await owl.AcknowledgeAsync(actor, turnId, receiptId, "applied", resourceId, name, default));
        Assert.Equal(2, acknowledgements.Distinct().Count());

        Task<TelegramOwlTurn?> Turn(string text, Guid? reply = null) => owl.TurnAsync(actor, turnId, text, date, allowed, reply, null, default);
    }

    private sealed class AdjustableTime(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
