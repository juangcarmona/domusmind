using DomusMind.Modules.Documents;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Application.Abstractions.Integrations.Herd;
using DomusMind.Application.Abstractions.Integrations.Knowledge;
using DomusMind.Application.Features.Documents;
using DomusMind.Contracts.Documents;

namespace DomusMind.Infrastructure.Tests.Documents;

public sealed partial class DocumentContentIndexPilotTests
{
    [DocumentQuestionPostgreSqlFact]
    public async Task QuestionsUseTheAuthorizedLibraryOrOneExactPdfAndResolveCitationsLocally()
    {
        await using var pilot = await Pilot.CreateAsync();
        await using var otherHome = await Pilot.CreateAsync();
        var ct = CancellationToken.None;
        var yaker = new QuestionIndex();
        var menu = await Enroll(pilot, yaker, "Primaria come a las 13:30.", shared: true, ct);
        var invitation = await Enroll(pilot, yaker, "Ceremonia: 15 de mayo a las 18:00.", shared: true, ct);
        await Enroll(pilot, yaker, "Documento privado con un horario.", shared: false, ct);
        await Enroll(otherHome, yaker, "Documento de otro hogar.", shared: false, ct);
        var herd = new QuestionHerd(input =>
        {
            Assert.Equal(pilot.ReaderMember, input.AudienceId);
            Assert.Equal(pilot.FamilyId, input.HouseholdId);
            var menuEvidence = input.Evidence.Single(item => item.Text.Contains("13:30"));
            return Task.FromResult<HerdDocumentAnswer?>(Answer(new(menuEvidence.Id, "Primaria come a las 13:30.")));
        });

        var query = new AskDocumentQuestion.Query(pilot.FamilyId, pilot.Reader, "¿A qué hora come primaria?", "es", null, null);
        var answer = await Ask(pilot, yaker, herd, query, ct);
        Assert.Equal(2, yaker.LastScope.Count);
        Assert.Equal(2, herd.LastInput!.Evidence.Count);
        Assert.Contains(yaker.LastScope, pair => pair.SourceKey == $"document-{invitation.Id:D}");
        var citation = Assert.Single(answer.Quotes);
        Assert.Equal(menu.Id, citation.DocumentId);
        Assert.Equal(1, citation.FileRevision);
        Assert.Equal(1, citation.StartPage);
        Assert.Equal("Primaria come a las 13:30.", citation.Text);

        var selected = query with
        {
            DocumentId = menu.Id,
            FileRevision = 1,
            Question = "¿A qué hora come primaria por la mañana el 22 de diciembre?",
        };
        Assert.Equal(menu.Id, Assert.Single((await Ask(pilot, yaker, herd, selected, ct)).Quotes).DocumentId);
        Assert.Equal($"document-{menu.Id:D}", Assert.Single(yaker.LastScope).SourceKey);
        Assert.Single(herd.LastInput!.Evidence);
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task EmptyScopeAndAnUnauthorizedSelectedPdfNeverCallHerd()
    {
        await using var pilot = await Pilot.CreateAsync();
        var ct = CancellationToken.None;
        var yaker = new QuestionIndex();
        var original = await Enroll(pilot, yaker, "Documento privado.", shared: false, ct);
        var herd = new QuestionHerd(_ => throw new InvalidOperationException("Unauthorized inference"));
        var query = new AskDocumentQuestion.Query(pilot.FamilyId, pilot.Reader, "¿A qué hora?", "es", null, null);

        Assert.Equal("insufficient_evidence", (await Ask(pilot, yaker, herd, query, ct)).Status);
        Assert.Equal(0, yaker.NonEmptySearches);
        Assert.Equal(404, (await Assert.ThrowsAsync<DocumentException>(() =>
            Ask(pilot, yaker, herd, query with { DocumentId = original.Id, FileRevision = 1 }, ct))).Status);
        Assert.Equal(0, herd.Calls);
    }

    [DocumentQuestionPostgreSqlTheory]
    [InlineData("revoke")]
    [InlineData("replace")]
    [InlineData("withdraw")]
    public async Task ChangingAnyEvidenceDuringTheModelCallSuppressesTheWholeAnswer(string change)
    {
        await using var pilot = await Pilot.CreateAsync();
        var ct = CancellationToken.None;
        var yaker = new QuestionIndex();
        var original = await Enroll(pilot, yaker, "Primaria come a las 13:30.", shared: true, ct);
        await Enroll(pilot, yaker, "Ceremonia: 15 de mayo a las 18:00.", shared: true, ct);
        var herd = new QuestionHerd(async input =>
        {
            Assert.Equal(2, input.Evidence.Count);
            var unrelatedEvidence = input.Evidence.Single(item => item.Text.Contains("18:00"));
            switch (change)
            {
                case "revoke":
                    await pilot.SetReaders(original, [], ct);
                    break;
                case "replace":
                    await pilot.ReplacePdf(original, MenuPdf("La nueva hora es 14:30."), ct);
                    break;
                default:
                    await pilot.SetIndex(yaker, new(pilot.FamilyId, pilot.Owner, original.Id, false), ct);
                    break;
            }
            return Answer(new(unrelatedEvidence.Id, "18:00"));
        });
        var query = new AskDocumentQuestion.Query(pilot.FamilyId, pilot.Reader, "¿A qué hora?", "es", null, null);
        var error = await Assert.ThrowsAsync<DocumentException>(() => Ask(pilot, yaker, herd, query, ct));
        Assert.Equal("document_changed", error.Code);
        Assert.Equal(1, herd.Calls);
    }

    [DocumentQuestionPostgreSqlTheory]
    [InlineData("What do they eat today?", "en")]
    [InlineData("What are they serving next Tuesday?", "en")]
    [InlineData("¿Qué comen hoy?", "es")]
    [InlineData("¿Qué comen mañana?", "es")]
    [InlineData("¿Qué comen la semana pasada?", "es")]
    public async Task RelativeDateRequestsRequireAnExactDateWithoutCallingProviders(string question, string locale)
    {
        await using var pilot = await Pilot.CreateAsync();
        var ct = CancellationToken.None;
        var yaker = new QuestionIndex();
        await Enroll(pilot, yaker, "Martes 22: lentejas y fruta.", shared: true, ct);
        var herd = new QuestionHerd(_ => throw new InvalidOperationException("Relative date reached Herd"));
        var query = new AskDocumentQuestion.Query(pilot.FamilyId, pilot.Reader, question, locale, null, null);

        var error = await Assert.ThrowsAsync<DocumentException>(() => Ask(pilot, yaker, herd, query, ct));
        Assert.Equal("document_question_date_required", error.Code);
        Assert.Equal(0, yaker.NonEmptySearches);
        Assert.Equal(0, herd.Calls);
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task MissingFactAndCompositionOutageStayDistinctFromSearchResults()
    {
        await using var pilot = await Pilot.CreateAsync();
        var ct = CancellationToken.None;
        var yaker = new QuestionIndex();
        var invitation = await Enroll(pilot, yaker, "Ceremonia a las 18:00. Confirma la asistencia.", shared: true, ct);
        var query = new AskDocumentQuestion.Query(pilot.FamilyId, pilot.Reader, "¿Cuál es la cuenta bancaria?", "es", null, null);

        var absent = await Ask(pilot, yaker, new QuestionHerd(input =>
        {
            Assert.Single(input.Evidence);
            return Task.FromResult<HerdDocumentAnswer?>(new("insufficient_evidence", [], "fixture", "fixture-execution"));
        }), query, ct);
        Assert.Equal("insufficient_evidence", absent.Status);
        Assert.Empty(absent.Quotes);

        foreach (var herd in new[] {
                     new QuestionHerd(_ => Task.FromResult<HerdDocumentAnswer?>(null)),
                     new QuestionHerd(input => Task.FromResult<HerdDocumentAnswer?>(Answer(new(input.Evidence[0].Id, "Invented account"))))
                 })
        {
            var error = await Assert.ThrowsAsync<DocumentException>(() => Ask(pilot, yaker, herd, query, ct));
            Assert.Equal("document_question_unavailable", error.Code);
        }

        Assert.Equal(invitation.Id, Assert.Single((await pilot.Search(yaker,
            new(pilot.FamilyId, pilot.Reader, "ceremonia", "text"), ct)).Passages).DocumentId);
    }

    private static async Task<DocumentModel> Enroll(Pilot pilot, QuestionIndex yaker, string text, bool shared, CancellationToken ct)
    {
        var document = await pilot.CreatePdf(MenuPdf(text), ct);
        if (shared) document = await pilot.SetReaders(document, [pilot.ReaderMember], ct);
        Assert.Equal("ready", (await pilot.SetIndex(yaker, new(pilot.FamilyId, pilot.Owner, document.Id, true), ct)).State);
        return document;
    }

    private static async Task<DocumentQuestionModel> Ask(Pilot pilot, QuestionIndex yaker, QuestionHerd herd,
        AskDocumentQuestion.Query query, CancellationToken ct)
    {
        await using var db = pilot.OpenDb();
        var search = new SearchDocumentContent(db, pilot.Access(db),
            new PdfDocumentTextExtractor(), yaker);
        return await new AskDocumentQuestion.Handler(search, herd).Handle(query, ct);
    }

    private static HerdDocumentAnswer Answer(HerdDocumentQuote quote) => new("answered", [quote], "fixture", "fixture-execution");

    private sealed class QuestionHerd(Func<HerdDocumentAnswerInput, Task<HerdDocumentAnswer?>> answer) : IHerdDocumentAnswersClient
    {
        public HerdDocumentAnswerInput? LastInput { get; private set; }
        public int Calls { get; private set; }
        public bool PersonalQuestionsEnabled { get; init; } = true;

        public Task<HerdDocumentAnswer?> AnswerAsync(HerdDocumentAnswerInput input, CancellationToken ct)
        {
            LastInput = input;
            Calls++;
            return answer(input);
        }
    }

    private sealed class QuestionIndex : IYakerClient
    {
        private readonly Dictionary<string, YakerPublication> _published = new();
        public IReadOnlyList<YakerSourceRevision> LastScope { get; private set; } = [];
        public int NonEmptySearches { get; private set; }
        public string? LastQuery { get; private set; }

        public Task<YakerOperation> PublishAsync(string sourceKey, YakerPublication publication, CancellationToken ct)
        {
            _published[sourceKey] = publication;
            return Task.FromResult(new YakerOperation(Guid.NewGuid(), sourceKey,
                publication.Revision, "ready", publication.Revision, null));
        }

        public Task<IReadOnlyList<YakerPassage>> SearchRestrictedAsync(string query, YakerSearchMode mode, int limit,
            IReadOnlyList<YakerSourceRevision> sourceRevisions, CancellationToken ct)
        {
            LastScope = sourceRevisions.ToArray();
            LastQuery = query;
            if (sourceRevisions.Count == 0) return Task.FromResult<IReadOnlyList<YakerPassage>>([]);
            NonEmptySearches++;
            // Include even unrequested candidates to exercise DomusMind's own scope check.
            return Task.FromResult<IReadOnlyList<YakerPassage>>(_published.Select(pair =>
                new YakerPassage(pair.Value.Text, pair.Key, pair.Value.Revision, null, 1, 1)).ToArray());
        }

        public Task<IReadOnlyList<YakerPassage>> SearchAsync(string query, YakerSearchMode mode, int limit, CancellationToken ct) =>
            throw new InvalidOperationException("Broad search is forbidden");
        public Task<YakerOperation> GetOperationAsync(Guid operationId, CancellationToken ct) => throw new NotSupportedException();
        public Task WithdrawAsync(string sourceKey, string expectedRevision, CancellationToken ct)
        {
            _published.Remove(sourceKey);
            return Task.CompletedTask;
        }

        public async Task<bool> RetireExactRevisionAsync(string sourceKey, string expectedRevision, CancellationToken ct)
        {
            await WithdrawAsync(sourceKey, expectedRevision, ct);
            return true;
        }
    }

    private static bool HasTestDatabase => OperatingSystem.IsLinux() &&
        !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DOMUSMIND_TEST_POSTGRES"));

    [AttributeUsage(AttributeTargets.Method)]
    private sealed class DocumentQuestionPostgreSqlTheoryAttribute : TheoryAttribute
    {
        public DocumentQuestionPostgreSqlTheoryAttribute()
        {
            if (!HasTestDatabase) Skip = "Requires a Linux private volume and disposable PostgreSQL.";
        }
    }

    [AttributeUsage(AttributeTargets.Method)]
    private sealed class DocumentQuestionPostgreSqlFactAttribute : FactAttribute
    {
        public DocumentQuestionPostgreSqlFactAttribute()
        {
            if (!HasTestDatabase) Skip = "Requires a Linux private volume and disposable PostgreSQL.";
        }
    }
}
