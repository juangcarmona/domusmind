using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Contracts.Chats.Telegram;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed partial class TelegramDocumentImportPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task Document_answer_approval_is_manager_only_and_bound_to_the_verified_pairing()
    {
        if (!OperatingSystem.IsLinux()) return;
        var herd = new GroupAnswerHerd(_ => throw new InvalidOperationException("No group composition is authorized"));
        await using var import = await CreateAnswerHarness(new GroupAnswerIndex(), herd);
        var f = import.Fixture;
        var settings = await GetIntegration(f);
        var pairing = settings.Pairing!;
        Assert.True(settings.DocumentAnswers!.Available);
        Assert.False(settings.DocumentAnswers.Enabled);
        var disclosures = (await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId))).Disclosures;
        await f.Send(new CreateTelegramReadGrantCommand(f.FamilyId, f.ManagerId,
            new(["Agenda"], true, [], "Europe/Madrid", 1, false, disclosures.Revision, true)));
        await using var db = f.Open();
        var grant = await db.Set<TelegramReadGrantRecord>().AsNoTracking().SingleAsync();
        var existingDelivery = new TelegramPublicationJobRecord
        {
            Id = Guid.NewGuid(), PairingId = pairing.Id, FamilyId = f.FamilyId, GrantId = grant.Id,
            Name = "Existing synthetic delivery", AtLocal = new(9, 0), TimeZoneId = "Europe/Madrid",
            State = "Enabled", Revision = 3, EnabledRevision = 3, PairingGeneration = pairing.Generation,
            GrantRevision = grant.Revision, DisclosedRouteRevision = grant.DisclosedRouteRevision,
            AuthorizedByUserId = f.ManagerId, CreatedByUserId = f.ManagerId, CreatedAtUtc = f.Clock.Now.UtcDateTime,
            LocalDateFence = new(2026, 12, 13),
        };
        db.Add(existingDelivery);
        await db.SaveChangesAsync();
        Assert.False((await GetIntegration(f)).DocumentAnswers!.Enabled);
        var request = new TelegramDocumentAnswerConsentRequest(pairing.Id, pairing.Generation, settings.DocumentAnswers.Revision, true,
            settings.DocumentAnswers.DisclosureRevision);
        Assert.Null((await f.Query(new GetTelegramIntegrationQuery(f.FamilyId, f.MemberId))).DocumentAnswers);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            f.Send(new SetTelegramDocumentAnswerConsentCommand(f.FamilyId, f.MemberId, request)));

        f.Bot.Count++;
        var unsafeAudience = await Assert.ThrowsAsync<TelegramOperationException>(() =>
            f.Send(new SetTelegramDocumentAnswerConsentCommand(f.FamilyId, f.ManagerId, request)));
        Assert.Equal("audience_unverified", unsafeAudience.Code);
        Assert.False((await GetIntegration(f)).DocumentAnswers!.Enabled);
        f.Bot.Count--;

        Assert.Equal("Enabled", (await f.Send(new SetTelegramDocumentAnswerConsentCommand(f.FamilyId, f.ManagerId, request))).State);
        Assert.True((await GetIntegration(f)).DocumentAnswers!.Enabled);
        var stale = await Assert.ThrowsAsync<TelegramOperationException>(() =>
            f.Send(new SetTelegramDocumentAnswerConsentCommand(f.FamilyId, f.ManagerId, request with { Enabled = false })));
        Assert.Equal("concurrent_or_conflicting_change", stale.Code);
        await SetCurrentDocumentAnswerConsent(f, false);
        Assert.Equivalent(grant, await db.Set<TelegramReadGrantRecord>().AsNoTracking().SingleAsync(), strict: true);
        Assert.Equivalent(existingDelivery, await db.Set<TelegramPublicationJobRecord>().AsNoTracking().SingleAsync(), strict: true);

        await SetCurrentDocumentAnswerConsent(f, true);
        await f.Send(new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, settings.Bindings.Select(binding => binding.Id).ToArray()));
        Assert.False((await GetIntegration(f)).DocumentAnswers!.Enabled);
        await SetCurrentDocumentAnswerConsent(f, true);
        await f.Send(new DisconnectTelegramGroupCommand(f.FamilyId, f.ManagerId));
        await f.Pair();
        var replacement = await GetIntegration(f);
        Assert.NotEqual(pairing.Id, replacement.Pairing!.Id);
        Assert.False(replacement.DocumentAnswers!.Enabled);
        Assert.Empty(herd.Inputs);
    }

    [TelegramPostgreSqlFact]
    public async Task Disabling_group_answers_during_inference_cancels_the_reply()
    {
        if (!OperatingSystem.IsLinux()) return;
        TelegramDatabaseFixture f = null!;
        var herd = new GroupAnswerHerd(async input =>
        {
            await SetCurrentDocumentAnswerConsent(f, false);
            return ExtractiveAnswer(Assert.Single(input.Evidence).Id, "Lunes: lentejas");
        });
        await using var import = await CreateAnswerHarness(new GroupAnswerIndex(), herd);
        f = import.Fixture;
        await SetCurrentDocumentAnswerConsent(f, true);
        await ImportIndexedDocument(import, 218, "Menu compartido", shared: true);
        var before = f.Messages.Sent.Count;

        var id = await import.Answers.Mention("@fixture_bot ¿Qué dice el comedor del lunes?", 219);
        Assert.False(await import.Answers.Produce(id));
        await import.Answers.Deliver(id);
        Assert.Equal(before, f.Messages.Sent.Count);
        Assert.Single(herd.Inputs);
        Assert.False((await GetIntegration(f)).DocumentAnswers!.Enabled);
    }
}
