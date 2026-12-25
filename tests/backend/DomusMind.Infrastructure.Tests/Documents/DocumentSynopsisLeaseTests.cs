using DomusMind.Application.Features.Documents;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Modules.Documents;
using DomusMind.Infrastructure.Documents;
using Microsoft.EntityFrameworkCore;
namespace DomusMind.Infrastructure.Tests.Documents;
public sealed partial class DocumentContentIndexPilotTests
{
    [DocumentQuestionPostgreSqlFact]
    public async Task SecondBatchItemReceivesItsFullLease()
    {
        await using var p = await Pilot.CreateAsync();
        await FamilyPdf(p, p.Owner, "First", Guid.NewGuid());
        await FamilyPdf(p, p.Owner, "Second", Guid.NewGuid());
        var clock = new SynopsisLeaseClock();
        var calls = 0;
        double remaining = 0;
        await RunSynopsisWork(p, clock, new SynopsisLeaseGenerator(async file =>
        {
            if (++calls == 1) clock.Advance(70);
            else
            {
                await using var db = p.OpenDb();
                var until = (await db.Set<DocumentSynopsis>().AsNoTracking().SingleAsync(s => s.FileId == file)).NextAttemptAtUtc;
                remaining = (until - clock.GetUtcNow().UtcDateTime).TotalSeconds;
            }
            return "generated";
        }));
        Assert.Equal(2, calls);
        Assert.InRange(remaining, 119.99, 120.01);
    }

    [DocumentQuestionPostgreSqlTheory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ExpiredOwnerCannotFinalizeAReclaimedLease(bool humanCorrection)
    {
        await using var p = await Pilot.CreateAsync();
        var pdf1 = await FamilyPdf(p, p.Owner, "First", Guid.NewGuid());
        var pdf2 = await FamilyPdf(p, p.Owner, "Second", Guid.NewGuid());
        var clock = new SynopsisLeaseClock();
        var oldStarted = new TaskCompletionSource<Guid>(TaskCreationOptions.RunContinuationsAsynchronously);
        var oldRelease = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var freshStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var freshRelease = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var original = RunSynopsisWork(p, clock, new SynopsisLeaseGenerator(async file =>
        {
            if (++calls == 1) { clock.Advance(70); return "first"; }
            oldStarted.SetResult(file);
            await oldRelease.Task;
            return "expired owner";
        }));
        var target = await oldStarted.Task.WaitAsync(TimeSpan.FromSeconds(15));
        DateTime leaseUntil;
        await using (var db = p.OpenDb()) leaseUntil = (await db.Set<DocumentSynopsis>().AsNoTracking().SingleAsync(s => s.FileId == target)).NextAttemptAtUtc;
        Console.WriteLine($"secondLeaseSeconds={(leaseUntil-clock.GetUtcNow().UtcDateTime).TotalSeconds}");
        clock.Advance(130); // Expire even a corrected full lease before a replacement claims it.
        var fresh = RunSynopsisWork(p, clock, new SynopsisLeaseGenerator(async file =>
        {
            Assert.Equal(target, file);
            freshStarted.SetResult();
            await freshRelease.Task;
            return "fresh lease owner";
        }));
        await freshStarted.Task.WaitAsync(TimeSpan.FromSeconds(15));
        if (humanCorrection)
        {
            await using var db = p.OpenDb();
            var id = (await db.Set<DocumentSynopsis>().AsNoTracking().SingleAsync(s => s.FileId == target)).DocumentId.Value;
            var pdf = pdf1.Id == id ? pdf1 : pdf2;
            var before = await Synopsis(p, p.Owner, pdf.Id);
            await SynopsisManager(p, db).Handle(new UpdateDocumentSynopsis.Command(p.FamilyId, p.Owner, pdf.Id,
                new(1, pdf.Version, before.Version, "human correction")), default);
        }
        oldRelease.SetResult();
        await original;
        string? duringNewLease;
        await using (var db = p.OpenDb()) duringNewLease = (await db.Set<DocumentSynopsis>().AsNoTracking().SingleAsync(s => s.FileId == target)).Text;
        freshRelease.SetResult();
        await fresh;
        await using var check = p.OpenDb();
        var final = await check.Set<DocumentSynopsis>().AsNoTracking().SingleAsync(s => s.FileId == target);
        Console.WriteLine($"human={humanCorrection}; textWhileFreshLeaseActive={duringNewLease}; final={final.Text}; attempts={final.Attempts}");
        Assert.Equal(humanCorrection ? "human correction" : null, duringNewLease);
        Assert.Equal(humanCorrection ? "human correction" : "fresh lease owner", final.Text);
    }
    private static async Task RunSynopsisWork(Pilot p, TimeProvider clock, IDocumentSynopsisGenerator generator)
    {
        await using var db = p.OpenDb();
        await new DocumentSynopsisWork(db, p.Access(db), p.Storage, new DocumentWriteLock(db), new SynopsisInput(), clock, generator).ProcessAsync(default);
    }
    private sealed class SynopsisLeaseClock : TimeProvider
    {
        private DateTimeOffset now = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => now;
        internal void Advance(int seconds) => now = now.AddSeconds(seconds);
    }
    private sealed class SynopsisLeaseGenerator(Func<Guid, Task<string>> action) : IDocumentSynopsisGenerator
    {
        public async Task<GeneratedDocumentSynopsis?> GenerateAsync(Guid family, Guid document, Guid file, DocumentSynopsisInput input, CancellationToken ct)
            => new("ready", await action(file), "review-fixture");
    }
}
