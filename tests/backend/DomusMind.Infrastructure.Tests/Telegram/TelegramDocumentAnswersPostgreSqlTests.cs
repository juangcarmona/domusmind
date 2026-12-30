using DomusMind.Domain.Family.ValueObjects;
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
    public async Task On_Monday_the_groups_question_about_tomorrow_cites_the_Tuesday_menu_on_page_two()
    {
        if (!OperatingSystem.IsLinux()) return;
        const string tuesday = "Martes: garbanzos y manzana.";
        var index = new GroupAnswerIndex { Page = 2, OnlyQuote = tuesday };
        var herd = new GroupAnswerHerd(input =>
        {
            Assert.Contains("martes, 15 de diciembre", input.Question);
            return Task.FromResult<HerdDocumentAnswer?>(ExtractiveAnswer(Assert.Single(input.Evidence).Id, tuesday));
        });
        await using var import = await CreateAnswerHarness(index, herd, tuesday);
        var f = import.Fixture;
        await using (var db = f.Open())
        {
            var family = await db.Families.SingleAsync();
            family.UpdateSettings(family.Name, family.PrimaryLanguageCode, family.FirstDayOfWeek,
                family.DateFormatPreference, f.Clock.Now.UtcDateTime, "Europe/Madrid");
            await db.SaveFamiliesAsync();
        }
        await SetCurrentDocumentAnswerConsent(f, true);
        var document = await ImportIndexedDocument(import, 144, "Menú escolar", shared: true);
        var before = f.Messages.Sent.Count;

        var id = await import.Answers.Mention("@fixture_bot ¿Qué comen mañana los niños?", 145);
        Assert.True(await import.Answers.Produce(id));
        await import.Answers.Deliver(id);

        var text = Assert.Single(f.Messages.Sent.Skip(before)).Text;
        Assert.Contains(tuesday, text);
        Assert.DoesNotContain("Lunes: lentejas", text);
        Assert.Contains("previsto", text);
        Assert.Contains("Menú escolar · pág. 2", text);
        Assert.Contains($"/documents/{document:D}?revision=1&page=2", text);
    }

    [TelegramPostgreSqlFact]
    public async Task Removing_a_child_from_the_contracts_readers_after_composition_prevents_group_delivery()
    {
        if (!OperatingSystem.IsLinux()) return;
        const string clause = "Contrato: el mantenimiento se revisa cada enero.";
        var herd = new GroupAnswerHerd(input => Task.FromResult<HerdDocumentAnswer?>(
            ExtractiveAnswer(Assert.Single(input.Evidence).Id, clause)));
        await using var import = await CreateAnswerHarness(new GroupAnswerIndex(), herd, firstPage: clause);
        var f = import.Fixture;
        await using (var db = f.Open())
        {
            var family = await db.Families.Include(item => item.Members).SingleAsync();
            var member = family.Members.Single(person => person.AuthUserId == f.MemberId);
            family.UpdateMember(member.Id, member.Name, MemberRole.Child, false, null, f.Clock.Now.UtcDateTime);
            await db.SaveFamiliesAsync();
        }
        await SetCurrentDocumentAnswerConsent(f, true);
        var document = await ImportIndexedDocument(import, 146, "Contrato sintético", shared: true);
        var before = f.Messages.Sent.Count;

        var id = await import.Answers.Mention("@fixture_bot Documentos: ¿qué dice el contrato?", 147);
        Assert.True(await import.Answers.Produce(id));
        await using (var db = f.Open())
        {
            var stored = await db.Docs().Set<HouseholdDocument>().SingleAsync(item => item.Id == new DocumentId(document));
            await f.Send(new SetDocumentReaders.Command(f.FamilyId, f.ManagerId, document, stored.Version, [f.ManagerPersonId]));
        }
        await import.Answers.Deliver(id);

        Assert.Single(herd.Inputs);
        Assert.Equal(before, f.Messages.Sent.Count);
    }

    [TelegramPostgreSqlFact]
    public async Task Meal_questions_route_before_Agenda_and_distinguish_indexing_states()
    {
        if (!OperatingSystem.IsLinux()) return;
        var index = new GroupAnswerIndex();
        var herd = new GroupAnswerHerd(input => Task.FromResult<HerdDocumentAnswer?>(
            ExtractiveAnswer(Assert.Single(input.Evidence).Id, "Lunes: lentejas")));
        await using var import = await CreateAnswerHarness(index, herd);
        var h = import.Answers;
        var f = import.Fixture;
        await using (var db = f.Open())
        {
            var home = await db.Families.SingleAsync();
            home.UpdateSettings(home.Name, home.PrimaryLanguageCode, home.FirstDayOfWeek,
                home.DateFormatPreference, f.Clock.Now.UtcDateTime, "Europe/Madrid");
            await db.SaveFamiliesAsync();
            await db.SaveChangesAsync();
        }
        await SetCurrentDocumentAnswerConsent(f, true);
        var privateId = new DocumentId(await ImportIndexedDocument(import, 152, "Menú privado", shared: false));
        await SetIndexState(privateId, "failed");
        Assert.Contains("No encontré información suficiente", await Ask("¿Qué comieron ayer?", 153));
        Assert.Empty(herd.Inputs);
        Assert.Equal(0, index.Searches);

        var sharedId = new DocumentId(await ImportIndexedDocument(import, 154, "Menú compartido", shared: true));
        await SetIndexState(sharedId, "pending");
        Assert.Contains("aún está en preparación", await Ask("¿Qué comieron ayer?", 155));
        await SetIndexState(sharedId, "failed");
        Assert.Contains("no está disponible", await Ask("¿Qué comerán mañana?", 156));
        Assert.Empty(herd.Inputs);
        Assert.Equal(0, index.Searches);

        await SetIndexState(sharedId, "ready");
        Assert.Contains("Lunes: lentejas", await Ask("¿Qué comieron ayer?", 157));
        Assert.Contains("domingo, 13 de diciembre", herd.Inputs[0].Question);
        Assert.Contains("Lunes: lentejas", await Ask("¿Qué van a comer mañana?", 158));
        Assert.Contains("martes, 15 de diciembre", herd.Inputs[1].Question);
        Assert.Equal(2, index.Searches);

        async Task<string> Ask(string question, long update)
        {
            var id = await h.Mention("@fixture_bot " + question, update);
            Assert.True(await h.Produce(id));
            await h.Deliver(id);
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
    public async Task Telegram_uses_the_household_date_when_personal_questions_are_disabled()
    {
        if (!OperatingSystem.IsLinux()) return;
        var index = new GroupAnswerIndex();
        var herd = new GroupAnswerHerd(input => Task.FromResult<HerdDocumentAnswer?>(
            ExtractiveAnswer(Assert.Single(input.Evidence).Id, "Lunes: lentejas"))) { PersonalQuestionsEnabled = false };
        await using var import = await CreateAnswerHarness(index, herd);
        var f = import.Fixture;
        await using (var db = f.Open())
        {
            var family = await db.Families.SingleAsync();
            family.UpdateSettings(family.Name, family.PrimaryLanguageCode, family.FirstDayOfWeek,
                family.DateFormatPreference, f.Clock.Now.UtcDateTime, "America/Los_Angeles");
            await db.SaveFamiliesAsync();
            await db.SaveChangesAsync();
        }
        await SetCurrentDocumentAnswerConsent(f, true);
        var document = await ImportIndexedDocument(import, 175, "Horario escolar", shared: true);

        var id = await import.Answers.Mention("@fixture_bot ¿Qué dice el comedor para hoy y mañana?", 176);
        Assert.True(await import.Answers.Produce(id));
        await import.Answers.Deliver(id);
        var input = Assert.Single(herd.Inputs);
        Assert.Equal(HerdDocumentAudienceKind.TelegramGroup, input.AudienceKind);
        Assert.Contains("domingo, 13 de diciembre de 2026", input.Question);
        Assert.Contains("lunes, 14 de diciembre de 2026", input.Question);
        Assert.Equal(index.LastQuery, input.Question);
        var text = f.Messages.Sent.Last().Text;
        Assert.Contains("Fechas consultadas: domingo, 13 de diciembre de 2026", text);
        Assert.Contains($"/documents/{document:D}?revision=1&page=1", text);
    }

    [TelegramPostgreSqlFact]
    public async Task Telegram_document_answers_use_the_current_pairing_and_cite_only_supported_quotes()
    {
        if (!OperatingSystem.IsLinux()) return;
        var index = new GroupAnswerIndex();
        var herd = new GroupAnswerHerd(input =>
        {
            var quote = input.Question.Contains("boda", StringComparison.Ordinal) ? "ceremonia a las 18:00" : "Lunes: lentejas";
            var excerpt = Assert.Single(input.Evidence);
            return Task.FromResult<HerdDocumentAnswer?>(ExtractiveAnswer(excerpt.Id, quote));
        });
        await using var import = await CreateAnswerHarness(index, herd);
        var f = import.Fixture;
        await SetCurrentDocumentAnswerConsent(f, true);
        var shared = await ImportIndexedDocument(import, 180, "Horario y boda", shared: true);
        var privateDocument = await ImportIndexedDocument(import, 181, "PRIVADO", shared: false);
        var before = f.Messages.Sent.Count;

        var wedding = await import.Answers.Mention("@fixture_bot ¿A qué hora es la ceremonia de la boda?", 182);
        Assert.True(await import.Answers.Produce(wedding));
        await import.Answers.Deliver(wedding);
        var input = Assert.Single(herd.Inputs);
        Assert.Equal(HerdDocumentAudienceKind.TelegramGroup, input.AudienceKind);
        Assert.Equal((await GetIntegration(f)).Pairing!.Id, input.AudienceId);
        Assert.NotEqual(f.ManagerPersonId, input.AudienceId);
        Assert.Equal(f.FamilyId, input.HouseholdId);
        Assert.Equal($"document-{shared:D}", Assert.Single(index.LastScope).SourceKey);
        Assert.DoesNotContain(index.LastScope, pair => pair.SourceKey == $"document-{privateDocument:D}");
        var weddingReply = Assert.Single(f.Messages.Sent.Skip(before)).Text;
        Assert.Contains("ceremonia a las 18:00", weddingReply);
        Assert.Contains($"/documents/{shared:D}?revision=1&page=1", weddingReply);
        Assert.DoesNotContain("cena", weddingReply);
        Assert.DoesNotContain("PRIVADO", weddingReply);

        var lunch = await import.Answers.Mention("@fixture_bot ¿Qué dice el horario del comedor del lunes?", 183);
        Assert.True(await import.Answers.Produce(lunch));
        await import.Answers.Deliver(lunch);
        Assert.Contains("Lunes: lentejas", f.Messages.Sent.Last().Text);
        Assert.DoesNotContain("y pera", f.Messages.Sent.Last().Text);
        Assert.Equal(0, f.Assistant.Calls);
    }

    [TelegramPostgreSqlFact]
    public async Task Personal_document_client_and_disabled_group_keep_legacy_search()
    {
        if (!OperatingSystem.IsLinux()) return;
        var herd = new GroupAnswerHerd(_ => throw new InvalidOperationException("No group composition is authorized"));
        await using var import = await CreateAnswerHarness(new GroupAnswerIndex(), herd);
        await SetCurrentDocumentAnswerConsent(import.Fixture, true);
        var legacyId = await ImportIndexedDocument(import, 190, "Menu", shared: true);
        // Recreate a pre-family-scope record: it retains its exact per-document Telegram grant,
        // not the later family-wide knowledge approval or dynamic member policy.
        await using (var legacyDb = import.Fixture.Open())
        {
            await legacyDb.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE documents.household_documents SET is_family_document = false, share_with_whole_family = false WHERE id = {legacyId}");
            var legacy = await legacyDb.Docs().Set<HouseholdDocument>().SingleAsync(x => x.Id == new DocumentId(legacyId));
            var reader = await legacyDb.Set<TelegramIdentityBindingRecord>().Where(binding => binding.UserId == import.Fixture.MemberId)
                .Select(binding => binding.PersonId).SingleAsync();
            legacy.SetReaders(new HashSet<MemberId> { new(reader) }, DateTime.UtcNow);
            await legacyDb.Docs().SaveChangesAsync();
        }
        await SetCurrentDocumentAnswerConsent(import.Fixture, false);

        var search = await import.Answers.Mention("@fixture_bot ¿Qué dice el menú del lunes?", 191);
        Assert.True(await import.Answers.Produce(search));
        await import.Answers.Deliver(search);
        Assert.Contains("Encontré estos pasajes", import.Fixture.Messages.Sent.Last().Text);

        await SetCurrentDocumentAnswerConsent(import.Fixture, true);
        await SetCurrentDocumentAnswerConsent(import.Fixture, false);
        var afterRenewal = await import.Answers.Mention("@fixture_bot ¿Qué dice el menú del lunes?", 192);
        Assert.True(await import.Answers.Produce(afterRenewal));
        await import.Answers.Deliver(afterRenewal);
        Assert.Contains("Encontré estos pasajes", import.Fixture.Messages.Sent.Last().Text);
        Assert.Empty(herd.Inputs);
    }

    [TelegramPostgreSqlFact]
    public async Task Telegram_document_answers_distinguish_date_clarification_absence_and_provider_failure()
    {
        if (!OperatingSystem.IsLinux()) return;
        var index = new GroupAnswerIndex();
        var herd = new GroupAnswerHerd(input => Task.FromResult<HerdDocumentAnswer?>(
            input.Question.Contains("cuenta") ? new("insufficient_evidence", [], "fixture", "fixture") : null));
        await using var import = await CreateAnswerHarness(index, herd);
        await SetCurrentDocumentAnswerConsent(import.Fixture, true);
        await ImportIndexedDocument(import, 200, "Horario escolar", shared: true);
        var searches = index.Searches;

        var today = await import.Answers.Mention("@fixture_bot ¿Qué comen hoy en el comedor?", 201);
        Assert.True(await import.Answers.Produce(today));
        await import.Answers.Deliver(today);
        Assert.Contains("Indica una fecha concreta", import.Fixture.Messages.Sent.Last().Text);
        Assert.Empty(herd.Inputs);
        Assert.Equal(searches, index.Searches);

        var absent = await import.Answers.Mention("@fixture_bot ¿Cuál es la cuenta para el regalo de boda?", 202);
        Assert.True(await import.Answers.Produce(absent));
        await import.Answers.Deliver(absent);
        Assert.Contains("No encontré información suficiente", import.Fixture.Messages.Sent.Last().Text);
        Assert.DoesNotContain("versión", import.Fixture.Messages.Sent.Last().Text);

        var down = await import.Answers.Mention("@fixture_bot ¿A qué hora es la boda?", 203);
        Assert.True(await import.Answers.Produce(down));
        await import.Answers.Deliver(down);
        Assert.Contains("La respuesta sobre documentos no está disponible", import.Fixture.Messages.Sent.Last().Text);
        Assert.DoesNotContain("lentejas", import.Fixture.Messages.Sent.Last().Text);
        Assert.Equal(2, herd.Inputs.Count);
    }

    [TelegramPostgreSqlFact]
    public async Task Revoking_an_unquoted_source_during_composition_suppresses_the_whole_reply()
    {
        if (!OperatingSystem.IsLinux()) return;
        TelegramDatabaseFixture f = null!;
        Guid withheld = default;
        var herd = new GroupAnswerHerd(async input =>
        {
            Assert.Equal(2, input.Evidence.Count);
            await f.Send(new RevokeDocumentTelegramSearch.Command(f.FamilyId, f.ManagerId, withheld));
            return ExtractiveAnswer(input.Evidence[0].Id, "Lunes: lentejas");
        });
        await using var import = await CreateAnswerHarness(new GroupAnswerIndex(), herd);
        f = import.Fixture;
        await SetCurrentDocumentAnswerConsent(f, true);
        await ImportIndexedDocument(import, 210, "Menu de referencia", shared: true);
        withheld = await ImportIndexedDocument(import, 211, "Otra referencia", shared: true);
        var before = f.Messages.Sent.Count;

        var id = await import.Answers.Mention("@fixture_bot ¿Qué dice el menú del lunes?", 212);
        Assert.False(await import.Answers.Produce(id));
        await import.Answers.Deliver(id);
        Assert.Equal(before, f.Messages.Sent.Count);
        Assert.Single(herd.Inputs);
    }

    [TelegramPostgreSqlFact]
    public async Task Deleting_a_document_during_composition_suppresses_the_reply_even_if_its_index_remains()
    {
        if (!OperatingSystem.IsLinux()) return;
        TelegramDatabaseFixture f = null!;
        DocumentId deleted = default;
        var herd = new GroupAnswerHerd(async input =>
        {
            await using var db = f.Open();
            Assert.Equal(1, await db.Docs().Set<HouseholdDocument>().Where(document => document.Id == deleted).ExecuteDeleteAsync());
            return ExtractiveAnswer(Assert.Single(input.Evidence).Id, "Lunes: lentejas");
        });
        await using var import = await CreateAnswerHarness(new GroupAnswerIndex(), herd);
        f = import.Fixture;
        await SetCurrentDocumentAnswerConsent(f, true);
        deleted = new(await ImportIndexedDocument(import, 216, "Menu que se retira", shared: true));
        var before = f.Messages.Sent.Count;

        var id = await import.Answers.Mention("@fixture_bot ¿Qué dice el menú del lunes?", 217);
        Assert.False(await import.Answers.Produce(id));
        await import.Answers.Deliver(id);
        Assert.Equal(before, f.Messages.Sent.Count);
        Assert.Single(herd.Inputs);
    }

    [TelegramPostgreSqlFact]
    public async Task Lost_audience_or_group_scope_at_the_final_send_check_suppresses_document_delivery()
    {
        if (!OperatingSystem.IsLinux()) return;
        var herd = new GroupAnswerHerd(input => Task.FromResult<HerdDocumentAnswer?>(
            ExtractiveAnswer(Assert.Single(input.Evidence).Id, "Lunes: lentejas")));
        await using var import = await CreateAnswerHarness(new GroupAnswerIndex(), herd);
        var f = import.Fixture;
        await SetCurrentDocumentAnswerConsent(f, true);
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
        string? secondPage = null, string firstPage = "Lunes: lentejas, arroz y pera. Boda: ceremonia a las 18:00; cena a las 20:00.")
    {
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        var page = builder.AddPage(595, 842);
        page.AddText(firstPage, 14, new PdfPoint(50, 760), font);
        if (secondPage is not null)
            builder.AddPage(595, 842).AddText(secondPage, 14, new PdfPoint(50, 760), font);
        var config = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["Telegram:DocumentGroupSearchEnabled"] = "true" }).Build();
        return ImportHarness.CreateAsync(builder.Build(), config, services =>
        {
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

    private static async Task<Guid> ImportIndexedDocument(ImportHarness import, long update, string title, bool shared)
    {
        var caption = shared ? $"@fixture_bot guarda y permite buscar para la familia: {title}"
            : $"@fixture_bot guarda en privado: {title}";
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
        public string? OnlyQuote { get; init; }
        public int Page { get; init; } = 1;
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
            // Include even unrequested candidates to exercise DomusMind's own scope check.
            return Task.FromResult<IReadOnlyList<YakerPassage>>(_published
                .Where(pair => OnlyQuote is null || pair.Value.Text.Contains(OnlyQuote, StringComparison.Ordinal)).Select(pair =>
                new YakerPassage(OnlyQuote ?? pair.Value.Text, pair.Key, pair.Value.Revision, null, Page, Page)).ToArray());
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
