using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Infrastructure.Tests.Documents;
using DomusMind.Modules.Documents;
using DomusMind.Modules.Documents.Contracts;
using System.Runtime.Versioning;
using DomusMind.Application.Abstractions.Integrations.Herd;
using DomusMind.Application.Abstractions.Integrations.Knowledge;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Domain.Documents;
using DomusMind.Domain.Family;
using DomusMind.Contracts.Chats.Telegram;
using DomusMind.Infrastructure.Documents;
using DomusMind.Infrastructure.Integrations.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed partial class TelegramDocumentImportPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task The_document_tool_only_searches_ready_group_indexes()
    {
        if (!OperatingSystem.IsLinux()) return;
        var index = new GroupAnswerIndex();
        var model = new TelegramFixtureConversation();
        await using var import = await CreateAnswerHarness(index, new GroupAnswerHerd(_ => throw new InvalidOperationException()), model);
        var f = import.Fixture;
        await EnableDocumentToolAsync(import, model);
        var privateId = new DocumentId(await ImportIndexedDocument(import, 152, "Private menu", shared: false));
        await SetIndexState(privateId, "failed");
        Assert.DoesNotContain("lentejas", await Ask(153));
        Assert.Equal(0, index.Searches);

        var sharedId = new DocumentId(await ImportIndexedDocument(import, 154, "Shared menu", shared: true));
        await SetIndexState(sharedId, "pending");
        Assert.DoesNotContain("lentejas", await Ask(155));
        await SetIndexState(sharedId, "failed");
        Assert.DoesNotContain("lentejas", await Ask(156));
        Assert.Equal(0, index.Searches);

        await SetIndexState(sharedId, "ready");
        Assert.Contains("Lunes: lentejas", await Ask(157));
        Assert.Equal(1, index.Searches);
        Assert.Equal($"document-{sharedId.Value:D}", Assert.Single(index.LastScope).SourceKey);

        async Task<string> Ask(long update)
        {
            var id = await import.Answers.Mention("@fixture_bot Synthetic request", update);
            Assert.True(await import.Answers.Produce(id));
            await import.Answers.Deliver(id);
            return f.Messages.Sent.Last().Text;
        }

        async Task SetIndexState(DocumentId id, string state)
        {
            await using var db = f.Open();
            Assert.Equal(1, await db.Docs().Set<DocumentContentIndex>().Where(row => row.DocumentId == id)
                .ExecuteUpdateAsync(set => set.SetProperty(row => row.State, state)));
        }
    }

    [TelegramPostgreSqlFact]
    public async Task The_model_receives_the_household_clock_and_passes_concrete_dates_to_document_search()
    {
        if (!OperatingSystem.IsLinux()) return;
        var index = new GroupAnswerIndex();
        var model = new TelegramFixtureConversation();
        var herd = new GroupAnswerHerd(_ => throw new InvalidOperationException()) { PersonalQuestionsEnabled = false };
        await using var import = await CreateAnswerHarness(index, herd, model);
        var f = import.Fixture;
        await using (var db = f.Open())
        {
            var family = await db.Families.SingleAsync();
            family.UpdateSettings(family.Name, family.PrimaryLanguageCode, family.FirstDayOfWeek,
                family.DateFormatPreference, f.Clock.Now.UtcDateTime, "America/Los_Angeles");
            await db.SaveFamiliesAsync();
            await db.SaveChangesAsync();
        }
        await EnableDocumentToolAsync(import, model, query: "2026-12-13 to 2026-12-14");
        var document = await ImportIndexedDocument(import, 175, "Synthetic schedule", shared: true);
        var script = model.Script!;
        model.Script = (input, ct) =>
        {
            Assert.Equal("America/Los_Angeles", input.TimeZone);
            Assert.Equal(TimeSpan.FromHours(-8), input.LocalTime.Offset);
            Assert.Equal(f.Clock.Now.UtcDateTime, input.LocalTime.UtcDateTime);
            return script(input, ct);
        };

        var id = await import.Answers.Mention("@fixture_bot Synthetic request", 176);
        Assert.True(await import.Answers.Produce(id));
        await import.Answers.Deliver(id);
        Assert.Equal("2026-12-13 to 2026-12-14", index.LastQuery);
        Assert.Contains($"/documents/{document:D}?revision=1&page=1", f.Messages.Sent.Last().Text);
        Assert.Empty(herd.Inputs);
    }

    [TelegramPostgreSqlFact]
    public async Task The_typed_document_tool_exposes_only_shared_sources_with_page_links()
    {
        if (!OperatingSystem.IsLinux()) return;
        var index = new GroupAnswerIndex();
        var model = new TelegramFixtureConversation();
        await using var import = await CreateAnswerHarness(index, new GroupAnswerHerd(_ => throw new InvalidOperationException()), model);
        var f = import.Fixture;
        await EnableDocumentToolAsync(import, model);
        var shared = await ImportIndexedDocument(import, 180, "Shared schedule", shared: true);
        var privateDocument = await ImportIndexedDocument(import, 181, "PRIVATE-SENTINEL", shared: false);
        var before = f.Messages.Sent.Count;

        var id = await import.Answers.Mention("@fixture_bot Synthetic request", 182);
        Assert.True(await import.Answers.Produce(id));
        await import.Answers.Deliver(id);
        Assert.Equal($"document-{shared:D}", Assert.Single(index.LastScope).SourceKey);
        Assert.DoesNotContain(index.LastScope, pair => pair.SourceKey == $"document-{privateDocument:D}");
        var reply = Assert.Single(f.Messages.Sent.Skip(before)).Text;
        Assert.Contains("Lunes: lentejas", reply);
        Assert.Contains($"/documents/{shared:D}?revision=1&page=1", reply);
        Assert.DoesNotContain("PRIVATE-SENTINEL", reply);
        Assert.Equal(1, model.Calls);
    }

    [TelegramPostgreSqlFact]
    public async Task A_scripted_document_search_cites_the_title_and_original_second_page()
    {
        if (!OperatingSystem.IsLinux()) return;
        const string quote = "Tuesday: chickpeas and an apple.";
        var index = new GroupAnswerIndex { Page = 2, Quote = quote };
        var model = new TelegramFixtureConversation();
        await using var import = await CreateAnswerHarness(index, new GroupAnswerHerd(_ => throw new InvalidOperationException()), model, quote);
        await EnableDocumentToolAsync(import, model, query: "Synthetic Tuesday menu");
        var document = await ImportIndexedDocument(import, 184, "Synthetic school menu", shared: true);
        var execution = await import.Answers.Mention("@fixture_bot Synthetic request", 185);

        Assert.True(await import.Answers.Produce(execution));
        await import.Answers.Deliver(execution);
        var reply = import.Fixture.Messages.Sent.Last().Text;
        Assert.Contains("Synthetic school menu", reply);
        Assert.Contains("pág. 2", reply);
        Assert.Contains($"/documents/{document:D}?revision=1&page=2", reply);
        Assert.Contains(quote, reply);
    }

    [TelegramPostgreSqlFact]
    public async Task Disabled_group_consent_does_not_expose_legacy_document_search()
    {
        if (!OperatingSystem.IsLinux()) return;
        var index = new GroupAnswerIndex();
        var model = new TelegramFixtureConversation();
        await using var import = await CreateAnswerHarness(index, new GroupAnswerHerd(_ => throw new InvalidOperationException()), model);
        await EnableDocumentToolAsync(import, model);
        await ImportIndexedDocument(import, 190, "Menu", shared: true);
        var f = import.Fixture;
        model.Script = async (input, ct) =>
        {
            await using var scope = f.Services.CreateAsyncScope();
            var tools = scope.ServiceProvider.GetRequiredService<ITelegramConversationTools>();
            Assert.DoesNotContain(ToolNames.SearchKnowledge, await tools.AllowedAsync(input.Scope, ct));
            Assert.Null(await tools.InvokeAsync(input.Scope, ToolNames.SearchKnowledge,
                JsonSerializer.SerializeToElement(new { query = "Synthetic request" }), ct));
            return new("Document access is unavailable.", []);
        };
        await SetCurrentDocumentAnswerConsent(f, false);
        var search = await import.Answers.Mention("@fixture_bot Synthetic request", 191);
        Assert.True(await import.Answers.Produce(search));
        await import.Answers.Deliver(search);
        Assert.Contains("Document access is unavailable.", f.Messages.Sent.Last().Text);
        Assert.Equal(0, index.Searches);
    }

    [TelegramPostgreSqlFact]
    public async Task Model_clarification_and_document_provider_outage_never_manufacture_citations()
    {
        if (!OperatingSystem.IsLinux()) return;
        var index = new GroupAnswerIndex();
        var model = new TelegramFixtureConversation();
        await using var import = await CreateAnswerHarness(index, new GroupAnswerHerd(_ => throw new InvalidOperationException()), model);
        var f = import.Fixture;
        await EnableDocumentToolAsync(import, model);
        var documentScript = model.Script!;
        await ImportIndexedDocument(import, 200, "Synthetic schedule", shared: true);
        model.Script = (_, _) => Task.FromResult<TelegramPlanningReply?>(new("What date should I look for?", []));
        var today = await import.Answers.Mention("@fixture_bot Synthetic ambiguous request", 201);
        Assert.True(await import.Answers.Produce(today));
        await import.Answers.Deliver(today);
        Assert.Contains("What date should I look for?", f.Messages.Sent.Last().Text);
        Assert.Equal(0, index.Searches);

        index.Unavailable = true;
        model.Script = documentScript;
        var down = await import.Answers.Mention("@fixture_bot Synthetic document request", 203);
        Assert.True(await import.Answers.Produce(down));
        await import.Answers.Deliver(down);
        Assert.Contains("Semantic document search is unavailable", f.Messages.Sent.Last().Text);
        Assert.DoesNotContain("/documents/", f.Messages.Sent.Last().Text);
        Assert.Equal(1, index.Searches);
    }

    [TelegramPostgreSqlFact]
    public async Task Revoking_an_unquoted_source_during_composition_suppresses_the_whole_reply()
    {
        if (!OperatingSystem.IsLinux()) return;
        var index = new GroupAnswerIndex();
        var model = new TelegramFixtureConversation();
        await using var import = await CreateAnswerHarness(index, new GroupAnswerHerd(_ => throw new InvalidOperationException()), model);
        var f = import.Fixture;
        Guid withheld = default;
        await EnableDocumentToolAsync(import, model, async () =>
        {
            Assert.Equal(2, index.LastScope.Count);
            await f.Send(new RevokeDocumentTelegramSearch.Command(f.FamilyId, f.ManagerId, withheld));
        });
        await ImportIndexedDocument(import, 210, "Reference menu", shared: true);
        withheld = await ImportIndexedDocument(import, 211, "Second reference", shared: true);
        var before = f.Messages.Sent.Count;

        var id = await import.Answers.Mention("@fixture_bot Synthetic request", 212);
        Assert.True(await import.Answers.Produce(id));
        await import.Answers.Deliver(id);
        Assert.Equal(before, f.Messages.Sent.Count);
        Assert.Equal(1, model.Calls);
    }

    [TelegramPostgreSqlFact]
    public async Task Deleting_a_document_during_composition_suppresses_the_reply_even_if_its_index_remains()
    {
        if (!OperatingSystem.IsLinux()) return;
        var model = new TelegramFixtureConversation();
        await using var import = await CreateAnswerHarness(new GroupAnswerIndex(),
            new GroupAnswerHerd(_ => throw new InvalidOperationException()), model);
        var f = import.Fixture;
        DocumentId deleted = default;
        await EnableDocumentToolAsync(import, model, async () =>
        {
            await using var db = f.Open();
            var documents = db.Docs();
            var document = await documents.Set<HouseholdDocument>().SingleAsync(item => item.Id == deleted);
            document.Delete(f.Clock.Now.UtcDateTime);
            await documents.SaveChangesAsync();
            Assert.True(await documents.Set<DocumentContentIndex>().AnyAsync(item => item.DocumentId == deleted));
        });
        deleted = new(await ImportIndexedDocument(import, 216, "Reference to remove", shared: true));
        var before = f.Messages.Sent.Count;

        var id = await import.Answers.Mention("@fixture_bot Synthetic request", 217);
        Assert.True(await import.Answers.Produce(id));
        await import.Answers.Deliver(id);
        Assert.Equal(before, f.Messages.Sent.Count);
        Assert.Equal(1, model.Calls);
    }

    [TelegramPostgreSqlFact]
    public async Task Lost_audience_or_group_scope_at_the_final_send_check_suppresses_document_delivery()
    {
        if (!OperatingSystem.IsLinux()) return;
        var model = new TelegramFixtureConversation();
        await using var import = await CreateAnswerHarness(new GroupAnswerIndex(),
            new GroupAnswerHerd(_ => throw new InvalidOperationException()), model);
        var f = import.Fixture;
        await EnableDocumentToolAsync(import, model);
        await ImportIndexedDocument(import, 220, "Menu de referencia", shared: true);

        var before = f.Messages.Sent.Count;
        var denied = await import.Answers.Mention("@fixture_bot ¿Qué dice el menú del lunes?", 221);
        Assert.True(await import.Answers.Produce(denied));
        await SetCurrentDocumentAnswerConsent(f, false);
        await SetCurrentDocumentAnswerConsent(f, true);
        await import.Answers.Deliver(denied);
        Assert.Equal(before, f.Messages.Sent.Count);

        var id = await import.Answers.Mention("@fixture_bot ¿Qué dice el menú del lunes?", 222);
        Assert.True(await import.Answers.Produce(id));
        var verifiedAfterClaim = false;
        f.Bot.DuringCount = async () =>
        {
            await using var db = f.Open();
            if (!await db.Set<TelegramExecutionRecord>().AnyAsync(row => row.Id == id && row.State == "Sending")) return;
            verifiedAfterClaim = true;
            f.Bot.Count++;
        };
        await import.Answers.Deliver(id);
        Assert.True(verifiedAfterClaim);
        Assert.Equal(before, f.Messages.Sent.Count);
        f.Bot.DuringCount = null;
        f.Bot.Count--;
        Assert.False((await GetIntegration(f)).DocumentAnswers!.Enabled);
    }

    [SupportedOSPlatform("linux")]
    private static Task<ImportHarness> CreateAnswerHarness(GroupAnswerIndex index, GroupAnswerHerd herd,
        TelegramFixtureConversation? model = null, string? secondPage = null)
    {
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        var page = builder.AddPage(595, 842);
        page.AddText("Lunes: lentejas, arroz y pera. Boda: ceremonia a las 18:00; cena a las 20:00.", 14, new PdfPoint(50, 760), font);
        if (secondPage is not null)
            builder.AddPage(595, 842).AddText(secondPage, 14, new PdfPoint(50, 760), font);
        var config = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["Telegram:DocumentGroupSearchEnabled"] = "true" }).Build();
        return ImportHarness.CreateAsync(builder.Build(), config, services =>
        {
            model?.Register(services);
            services.AddSingleton<IYakerClient>(index);
            services.AddSingleton<IHerdDocumentAnswersClient>(herd);
            services.AddSingleton<IDocumentTextExtractor, PdfDocumentTextExtractor>();
            services.AddScoped<IDocumentIndexWriteLock, DocumentIndexWriteLock>();
            services.AddScoped<ManageDocumentContentIndex>();
            services.AddScoped<DocumentKnowledgeWork>();
            services.AddScoped<IDocumentFamilyIndexEnroller>(provider => provider.GetRequiredService<DocumentKnowledgeWork>());
            services.AddScoped<TelegramGroupDocumentAnswers>();
        });
    }

    private static async Task EnableDocumentToolAsync(ImportHarness import, TelegramFixtureConversation model, Func<Task>? afterRead = null, string query = "Synthetic indexed schedule", bool issueReadGrant = true, Func<IServiceProvider>? provider = null)
    {
        var f = import.Fixture;
        await SetCurrentDocumentAnswerConsent(f, true);
        if (issueReadGrant)
        {
            var read = await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId));
            await f.Send(new CreateTelegramReadGrantCommand(f.FamilyId, f.ManagerId,
                new(["Agenda"], true, [], "Europe/Madrid", 1, true, read.Disclosures.Revision, true)));
        }
        model.Script = async (input, ct) =>
        {
            await using var scope = (provider?.Invoke() ?? f.Services).CreateAsyncScope();
            var tools = scope.ServiceProvider.GetRequiredService<ITelegramConversationTools>();
            var result = await tools.InvokeAsync(input.Scope, ToolNames.SearchKnowledge,
                JsonSerializer.SerializeToElement(new { query }), ct);
            Assert.NotNull(result);
            Assert.NotNull(result.Evidence);
            using var output = JsonDocument.Parse(result.Output);
            if (afterRead is not null) await afterRead();
            return new(string.Join("\n", output.RootElement.GetProperty("parts").EnumerateArray().Select(part => part.GetString())),
                [], [result.Evidence]);
        };
    }

    private static async Task<Guid> ImportIndexedDocument(ImportHarness import, long update, string title, bool shared)
    {
        var caption = shared ? $"@fixture_bot /save_search {title}"
            : $"@fixture_bot /save_private {title}";
        await import.ReceiveAsync(caption, update);
        await import.ProcessAsync();
        var f = import.Fixture;
        await using var db = f.Open();
        var id = await db.Docs().Set<HouseholdDocument>().Where(document => document.Title == title)
            .Select(document => document.Id).SingleAsync();
        if (!shared)
            await f.Send(new SetDocumentContentIndex.Command(f.FamilyId, f.ManagerId, id.Value, true));
        Assert.True(await IsReady(f, id, CancellationToken.None));
        return id.Value;
    }

    private static Task<TelegramIntegrationStatus> GetIntegration(TelegramDatabaseFixture f) =>
        f.Query(new GetTelegramIntegrationQuery(f.FamilyId, f.ManagerId));

    private static async Task<TelegramMutationResult> SetCurrentDocumentAnswerConsent(TelegramDatabaseFixture f, bool enabled)
    {
        var settings = await GetIntegration(f);
        var pairing = settings.Pairing!;
        return await f.Send(new SetTelegramDocumentAnswerConsentCommand(f.FamilyId, f.ManagerId,
            new(pairing.Id, pairing.Generation, settings.DocumentAnswers!.Revision, enabled, settings.DocumentAnswers.DisclosureRevision)));
    }

    private static HerdDocumentAnswer ExtractiveAnswer(string id, string quote) =>
        new("answered", [new(id, quote)], "fixture-model", "fixture-identifier");

    private sealed class GroupAnswerHerd(Func<HerdDocumentAnswerInput, Task<HerdDocumentAnswer?>> answer)
        : IHerdDocumentAnswersClient
    {
        public List<HerdDocumentAnswerInput> Inputs { get; } = [];
        public bool PersonalQuestionsEnabled { get; init; } = true;

        public Task<HerdDocumentAnswer?> AnswerAsync(HerdDocumentAnswerInput input, CancellationToken ct)
        {
            Inputs.Add(input);
            return answer(input);
        }
    }

    private sealed class GroupAnswerIndex : IYakerClient
    {
        private readonly Dictionary<string, YakerPublication> _published = new();
        public int Searches { get; private set; }
        public bool Unavailable { get; set; }
        public int Page { get; init; } = 1;
        public string? Quote { get; init; }
        public string? LastQuery { get; private set; }
        public IReadOnlyList<YakerSourceRevision> LastScope { get; private set; } = [];

        public Task<YakerOperation> PublishAsync(string key, YakerPublication publication, CancellationToken ct)
        {
            _published[key] = publication;
            return Task.FromResult(new YakerOperation(Guid.NewGuid(), key, publication.Revision, "ready", publication.Revision, null));
        }

        public Task<IReadOnlyList<YakerPassage>> SearchRestrictedAsync(string query, YakerSearchMode mode, int limit,
            IReadOnlyList<YakerSourceRevision> sourceRevisions, CancellationToken ct)
        {
            LastScope = sourceRevisions.ToArray();
            LastQuery = query;
            if (sourceRevisions.Count == 0) return Task.FromResult<IReadOnlyList<YakerPassage>>([]);
            Searches++;
            if (Unavailable) throw new YakerRequestException(System.Net.HttpStatusCode.ServiceUnavailable, "synthetic_outage", true);
            // Include even unrequested candidates to exercise DomusMind's own scope check.
            return Task.FromResult<IReadOnlyList<YakerPassage>>(_published.Select(pair =>
                new YakerPassage(Quote ?? pair.Value.Text, pair.Key, pair.Value.Revision, null, Page, Page)).ToArray());
        }

        public Task<IReadOnlyList<YakerPassage>> SearchAsync(string query, YakerSearchMode mode, int limit, CancellationToken ct) =>
            throw new InvalidOperationException("Broad search is forbidden");

        public Task<YakerOperation> GetOperationAsync(Guid operationId, CancellationToken ct) => throw new NotSupportedException();

        public Task WithdrawAsync(string key, string expectedRevision, CancellationToken ct)
        {
            _published.Remove(key);
            return Task.CompletedTask;
        }

        public async Task<bool> RetireExactRevisionAsync(string key, string expectedRevision, CancellationToken ct)
        {
            await WithdrawAsync(key, expectedRevision, ct);
            return true;
        }
    }
}
