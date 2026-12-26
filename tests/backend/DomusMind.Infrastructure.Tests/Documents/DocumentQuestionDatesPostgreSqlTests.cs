using DomusMind.Modules.Documents;
using DomusMind.Modules.Documents.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Tests.Documents;

public sealed partial class DocumentContentIndexPilotTests
{
    [DocumentQuestionPostgreSqlTheory]
    [InlineData("Europe/Madrid", "2027-01-03T23:30:00Z", "¿A qué hora come primaria hoy?", "es", "lunes, 4 de enero de 2027")]
    [InlineData("America/Los_Angeles", "2027-01-04T01:30:00Z", "What time is primary lunch today?", "en", "Sunday, 3 January 2027")]
    [InlineData("Asia/Tokyo", "2027-01-03T23:30:00Z", "¿A qué hora come primaria mañana?", "es", "martes, 5 de enero de 2027")]
    [InlineData("Europe/Madrid", "2027-03-28T22:30:00Z", "¿A qué hora come primaria hoy?", "es", "lunes, 29 de marzo de 2027")]
    [InlineData("Europe/Madrid", "2027-01-01T10:00:00Z", "¿A qué hora come primaria anteayer?", "es", "miércoles, 30 de diciembre de 2026")]
    public async Task RelativeDocumentDaysUseTheHouseholdZoneBeforeRetrieval(string zone, string utc,
        string question, string locale, string expected)
    {
        await using var pilot = await Pilot.CreateAsync();
        var ct = CancellationToken.None;
        var yaker = new QuestionIndex();
        await Enroll(pilot, yaker, "Primaria come a las 13:30.", shared: true, ct);
        var at = DateTimeOffset.Parse(utc, System.Globalization.CultureInfo.InvariantCulture);
        await SetQuestionZone(pilot, zone, at, ct);
        var herd = new QuestionHerd(input => Task.FromResult<DomusMind.Application.Abstractions.Integrations.Herd.HerdDocumentAnswer?>(
            Answer(new(input.Evidence.Single().Id, "Primaria come a las 13:30."))));
        var query = new AskDocumentQuestion.Query(pilot.FamilyId, pilot.Reader, question, locale, null, null);
        var result = await AskAt(pilot, yaker, herd, query, at, ct);

        Assert.Equal(expected, result.DateLabel);
        Assert.Contains(expected, herd.LastInput!.Question, StringComparison.Ordinal);
        Assert.Equal(herd.LastInput.Question, yaker.LastQuery);
        Assert.Equal("answered", result.Status);
        Assert.Single(result.Quotes);
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task MultipleDayReferencesAreResolvedAtOneHouseholdInstant()
    {
        await using var pilot = await Pilot.CreateAsync();
        var ct = CancellationToken.None;
        var yaker = new QuestionIndex();
        await Enroll(pilot, yaker, "Primaria come a las 13:30.", shared: true, ct);
        var at = DateTimeOffset.Parse("2027-01-03T23:30:00Z");
        await SetQuestionZone(pilot, "Europe/Madrid", at, ct);
        var herd = new QuestionHerd(_ => Task.FromResult<DomusMind.Application.Abstractions.Integrations.Herd.HerdDocumentAnswer?>(
            new("insufficient_evidence", [], "fixture", "fixture-execution")));
        var result = await AskAt(pilot, yaker, herd,
            new(pilot.FamilyId, pilot.Reader, "¿Qué comen hoy y mañana?", "es", null, null), at, ct);
        Assert.Equal("lunes, 4 de enero de 2027; martes, 5 de enero de 2027", result.DateLabel);
        Assert.Equal("insufficient_evidence", result.Status);
        Assert.Empty(result.Quotes);
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task UnsupportedPeriodsStillClarifyEvenWithAConfiguredHouseholdZone()
    {
        await using var pilot = await Pilot.CreateAsync();
        var at = DateTimeOffset.Parse("2027-01-03T23:30:00Z");
        await SetQuestionZone(pilot, "Europe/Madrid", at, CancellationToken.None);
        var yaker = new QuestionIndex();
        var herd = new QuestionHerd(_ => throw new InvalidOperationException("Unsupported period reached inference"));
        var error = await Assert.ThrowsAsync<DocumentException>(() => AskAt(pilot, yaker, herd,
            new(pilot.FamilyId, pilot.Reader, "¿Qué comen la semana que viene?", "es", null, null), at, CancellationToken.None));
        Assert.Equal("document_question_date_required", error.Code);
        Assert.Equal(0, yaker.NonEmptySearches);
        Assert.Equal(0, herd.Calls);
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task MissingHouseholdZoneDoesNotFallBackToTheServerDate()
    {
        await using var pilot = await Pilot.CreateAsync();
        var yaker = new QuestionIndex();
        var herd = new QuestionHerd(_ => throw new InvalidOperationException("Unknown household day reached inference"));
        var error = await Assert.ThrowsAsync<DocumentException>(() => AskAt(pilot, yaker, herd,
            new(pilot.FamilyId, pilot.Reader, "¿Qué comen hoy?", "es", null, null),
            DateTimeOffset.Parse("2027-01-03T23:30:00Z"), CancellationToken.None));
        Assert.Equal("document_question_date_required", error.Code);
        Assert.Equal(0, yaker.NonEmptySearches);
        Assert.Equal(0, herd.Calls);
    }

    [DocumentQuestionPostgreSqlFact]
    public async Task PersonalQuestionSurfaceCanBeOffWithoutGrantingOrInvokingIt()
    {
        await using var pilot = await Pilot.CreateAsync();
        var yaker = new QuestionIndex();
        var herd = new QuestionHerd(_ => throw new InvalidOperationException("Disabled personal surface called inference"))
            { PersonalQuestionsEnabled = false };
        await using var db = pilot.OpenDb();
        var status = await new GetDocumentsPilotStatus.Handler(pilot.Access(db), pilot.Storage, yaker, herd)
            .Handle(new GetDocumentsPilotStatus.Query(pilot.FamilyId, pilot.Reader), CancellationToken.None);
        Assert.False(status.QuestionsConfigured);
        Assert.True(status.ContentSearchConfigured);
        var error = await Assert.ThrowsAsync<DocumentException>(() => AskAt(pilot, yaker, herd,
            new(pilot.FamilyId, pilot.Reader, "¿A qué hora es la boda?", "es", null, null),
            DateTimeOffset.Parse("2027-01-03T23:30:00Z"), CancellationToken.None));
        Assert.Equal("document_question_unavailable", error.Code);
        Assert.Equal(0, yaker.NonEmptySearches);
        Assert.Equal(0, herd.Calls);
    }

    private static async Task SetQuestionZone(Pilot pilot, string zone, DateTimeOffset at, CancellationToken ct)
    {
        await using var db = pilot.OpenDb();
        var family = await db.Families.SingleAsync(ct);
        family.UpdateSettings(family.Name, family.PrimaryLanguageCode, family.FirstDayOfWeek,
            family.DateFormatPreference, at.UtcDateTime, zone);
        await db.SaveFamiliesAsync();
        await db.SaveChangesAsync(ct);
    }

    private static async Task<DocumentQuestionModel> AskAt(Pilot pilot, QuestionIndex yaker, QuestionHerd herd,
        AskDocumentQuestion.Query query, DateTimeOffset at, CancellationToken ct)
    {
        await using var db = pilot.OpenDb();
        var zones = new DomusMind.Modules.Family.DocumentFamilyTimeZoneReader(db.FamilyContext);
        var search = new DocumentContentSearch(db.Docs(), pilot.Access(db),
            new PdfDocumentTextExtractor(), zones, yaker);
        return await new AskDocumentQuestion.Handler(search, herd, new DocumentQuestionClock(at), zones).Handle(query, ct);
    }

    private sealed class DocumentQuestionClock(DateTimeOffset at) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => at;
    }
}
