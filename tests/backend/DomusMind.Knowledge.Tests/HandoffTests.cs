using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Memory;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Knowledge.Tests;

/// <summary>Handoffs are complete, exact and finite (UC-CONTINUE-AGENT-WORK, BR-MEMORY-IS-NOT-AUTHORITY). Session A and session B stand for two sessions with different models.</summary>
[Collection(ServerCollection.Name)]
public sealed class HandoffTests(TestServer server)
{
    private static SealHandoffRequest For(string recipient, string objective, params MemoryView[] entries) =>
        new(recipient, objective, [.. entries.Select(e => e.Id)]);

    private static async Task<Guid> SealAsync(MemoryWorld w, string sender, SealHandoffRequest request)
    {
        var sealedHandoff = await w.Sender.SealAsync(MemoryWorld.Actor(sender), request, CancellationToken.None);
        sealedHandoff.IsOk.Should().BeTrue($"sealing should work, got {sealedHandoff.Code}");
        return sealedHandoff.Value!.Id;
    }

    [Fact]
    public async Task The_recipient_receives_every_listed_entry_and_none_of_the_senders_other_private_notes()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        var context = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, MemoryWorld.SessionB, "The quote request went out on Monday.");
        var proposal = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.Result, MemoryWorld.SessionB, "The cheapest quote is 420 euros.");
        await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.PrivateNote, MemoryWorld.SessionA, "I do not trust the second supplier.");
        var id = await SealAsync(w, MemoryWorld.SessionA, For(MemoryWorld.SessionB, "Continue the boiler quote comparison.", context, proposal));

        var opening = await w.Receiver.OpenAsync(MemoryWorld.Actor(MemoryWorld.SessionB), id, CancellationToken.None);

        opening.Value.Should().BeEquivalentTo(new { Complete = true, Version = 1, Sender = MemoryWorld.SessionA, Objective = "Continue the boiler quote comparison." });
        opening.Value!.Entries.Select(e => e.Id).Should().Equal(context.Id, proposal.Id);
        opening.Value.Entries.Select(e => e.Body).Should().NotContain(b => b!.Contains("second supplier"));
        opening.Value.MissingEntryIds.Should().BeEmpty();
    }

    [Fact]
    public async Task A_private_note_cannot_be_listed_in_a_handoff()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        var note = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.PrivateNote, MemoryWorld.SessionA, "Ask for the invoice number first.");

        var sealedHandoff = await w.Sender.SealAsync(MemoryWorld.Actor(MemoryWorld.SessionA), For(MemoryWorld.SessionB, "Chase the invoice.", note), CancellationToken.None);

        sealedHandoff.Failure.Should().Be(Failure.Invalid);
        sealedHandoff.Code.Should().Be("handoff.private_note_not_shareable");
    }

    [Fact]
    public async Task The_handoff_lists_exact_ids_and_never_adds_similar_entries()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        var listed = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, "household", "Boiler quote, supplier one.");
        await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, "household", "Boiler quote, supplier two.");
        var id = await SealAsync(w, MemoryWorld.SessionA, For(MemoryWorld.SessionB, "Compare quotes.", listed));

        var opening = await w.Receiver.OpenAsync(MemoryWorld.Actor(MemoryWorld.SessionB), id, CancellationToken.None);

        opening.Value!.Entries.Should().ContainSingle().Which.Id.Should().Be(listed.Id);
    }

    [Fact]
    public async Task A_handoff_with_an_expired_entry_is_incomplete_and_shows_none_of_the_entries()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        var shortLived = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, "household", "Short lived context.", days: 2);
        var longLived = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, "household", "Long lived context.", days: 90);
        var id = await SealAsync(w, MemoryWorld.SessionA, For(MemoryWorld.SessionB, "Continue.", shortLived, longLived));
        w.Clock.Advance(TimeSpan.FromDays(3));

        var opening = await w.Receiver.OpenAsync(MemoryWorld.Actor(MemoryWorld.SessionB), id, CancellationToken.None);

        opening.Value.Should().BeEquivalentTo(new { Complete = false });
        opening.Value!.MissingEntryIds.Should().Equal(shortLived.Id);
        opening.Value.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task A_handoff_with_a_withdrawn_entry_is_incomplete()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        var entry = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, "household", "Context.");
        var id = await SealAsync(w, MemoryWorld.SessionA, For(MemoryWorld.SessionB, "Continue.", entry));
        (await w.Entries.WithdrawAsync(MemoryWorld.Actor(MemoryWorld.AliceActor), entry.Id, CancellationToken.None)).IsOk.Should().BeTrue();

        var opening = await w.Receiver.OpenAsync(MemoryWorld.Actor(MemoryWorld.SessionB), id, CancellationToken.None);

        opening.Value!.Complete.Should().BeFalse();
        opening.Value.MissingEntryIds.Should().Equal(entry.Id);
    }

    [Fact]
    public async Task A_handoff_with_an_entry_the_recipient_may_not_read_is_incomplete_and_does_not_show_it()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        var forC = await w.RecordAsync(MemoryWorld.SessionC, MemoryTypes.SessionContext, MemoryWorld.SessionA, "Held by C for A only.");
        var readable = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, "household", "Open context.");
        var id = await SealAsync(w, MemoryWorld.SessionA, For(MemoryWorld.SessionB, "Continue.", forC, readable));

        var opening = await w.Receiver.OpenAsync(MemoryWorld.Actor(MemoryWorld.SessionB), id, CancellationToken.None);

        opening.Value!.Complete.Should().BeFalse();
        opening.Value.MissingEntryIds.Should().Equal(forC.Id);
        opening.Value.Entries.Should().BeEmpty();
    }

    [Fact]
    public async Task A_handoff_with_an_entry_to_be_checked_again_is_incomplete()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        w.Agenda.Current["swimming-lesson"] = "v1";
        var entry = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, "household", "Swimming is on Mondays.", source: new MemorySourceRef("agenda", "swimming-lesson", "v1"));
        var id = await SealAsync(w, MemoryWorld.SessionA, For(MemoryWorld.SessionB, "Plan the week.", entry));
        w.Agenda.Current["swimming-lesson"] = "v2";

        var opening = await w.Receiver.OpenAsync(MemoryWorld.Actor(MemoryWorld.SessionB), id, CancellationToken.None);

        opening.Value!.Complete.Should().BeFalse();
        opening.Value.MissingEntryIds.Should().Equal(entry.Id);
    }

    [Fact]
    public async Task Only_the_named_recipient_can_open_a_handoff()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        var entry = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, "household", "Context.");
        var id = await SealAsync(w, MemoryWorld.SessionA, For(MemoryWorld.SessionB, "Continue.", entry));

        (await w.Receiver.OpenAsync(MemoryWorld.Actor(MemoryWorld.SessionC), id, CancellationToken.None)).Failure.Should().Be(Failure.NotFound);
        (await w.Receiver.OpenAsync(MemoryWorld.Actor(MemoryWorld.SessionA), id, CancellationToken.None)).Failure.Should().Be(Failure.NotFound);
    }

    [Fact]
    public async Task Sealing_needs_a_recipient_an_objective_and_entries_the_sender_can_read()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        var others = await w.RecordAsync(MemoryWorld.SessionC, MemoryTypes.PrivateNote, MemoryWorld.SessionC, "Not for A.");
        var mine = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, "household", "Context.");

        (await w.Sender.SealAsync(MemoryWorld.Actor(MemoryWorld.SessionA), new SealHandoffRequest("nobody", "Continue.", [mine.Id]), CancellationToken.None)).Code.Should().Be("handoff.recipient_invalid");
        (await w.Sender.SealAsync(MemoryWorld.Actor(MemoryWorld.SessionA), new SealHandoffRequest(MemoryWorld.SessionB, " ", [mine.Id]), CancellationToken.None)).Code.Should().Be("handoff.objective_required");
        (await w.Sender.SealAsync(MemoryWorld.Actor(MemoryWorld.SessionA), new SealHandoffRequest(MemoryWorld.SessionB, "Continue.", [mine.Id, mine.Id]), CancellationToken.None)).Code.Should().Be("handoff.entries_duplicated");
        (await w.Sender.SealAsync(MemoryWorld.Actor(MemoryWorld.SessionA), new SealHandoffRequest(MemoryWorld.SessionB, "Continue.", [others.Id]), CancellationToken.None)).Code.Should().Be("handoff.entry_not_listable");
        (await w.Sender.SealAsync(MemoryWorld.Actor(MemoryWorld.SessionA), new SealHandoffRequest(MemoryWorld.SessionB, "Continue.", [Guid.NewGuid()]), CancellationToken.None)).Code.Should().Be("handoff.entry_not_listable");
    }

    [Fact]
    public async Task Acknowledging_is_neither_approval_nor_execution()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        var proposal = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.Result, MemoryWorld.SessionB, "The cheapest quote is 420 euros.");
        var id = await SealAsync(w, MemoryWorld.SessionA, For(MemoryWorld.SessionB, "Finish the comparison.", proposal));
        var before = await w.Db.MemoryEntries.AsNoTracking().SingleAsync();

        var ack = await w.Receiver.AcknowledgeAsync(MemoryWorld.Actor(MemoryWorld.SessionB), id, 1, CancellationToken.None);
        var after = await w.Db.MemoryEntries.AsNoTracking().SingleAsync();
        var reopened = await w.Receiver.OpenAsync(MemoryWorld.Actor(MemoryWorld.SessionB), id, CancellationToken.None);

        ack.IsOk.Should().BeTrue();
        after.Should().BeEquivalentTo(before);
        after.State.Should().Be(MemoryEntryStates.Proposal);
        after.AcceptedBy.Should().BeNull();
        reopened.Value!.Acknowledged.Should().BeTrue();
        reopened.Value.Entries.Single().State.Should().Be(MemoryEntryStates.Proposal);
        (await w.Db.HandoffReceipts.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Acknowledging_twice_is_harmless()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        var entry = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, "household", "Context.");
        var id = await SealAsync(w, MemoryWorld.SessionA, For(MemoryWorld.SessionB, "Continue.", entry));

        await w.Receiver.AcknowledgeAsync(MemoryWorld.Actor(MemoryWorld.SessionB), id, 1, CancellationToken.None);
        var again = await w.Receiver.AcknowledgeAsync(MemoryWorld.Actor(MemoryWorld.SessionB), id, 1, CancellationToken.None);

        again.IsOk.Should().BeTrue();
        (await w.Db.HandoffReceipts.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task An_incomplete_handoff_cannot_be_acknowledged()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        var entry = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, "household", "Context.", days: 1);
        var id = await SealAsync(w, MemoryWorld.SessionA, For(MemoryWorld.SessionB, "Continue.", entry));
        w.Clock.Advance(TimeSpan.FromDays(2));

        var ack = await w.Receiver.AcknowledgeAsync(MemoryWorld.Actor(MemoryWorld.SessionB), id, 1, CancellationToken.None);

        ack.Failure.Should().Be(Failure.Conflict);
        ack.Code.Should().Be("handoff.incomplete");
    }

    [Fact]
    public async Task A_corrected_handoff_is_a_new_version_that_must_be_received_again()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        var first = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, "household", "Wrong context.");
        var second = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, "household", "Right context.");
        var id = await SealAsync(w, MemoryWorld.SessionA, For(MemoryWorld.SessionB, "Continue.", first));
        await w.Receiver.AcknowledgeAsync(MemoryWorld.Actor(MemoryWorld.SessionB), id, 1, CancellationToken.None);

        var corrected = await w.Sender.CorrectAsync(MemoryWorld.Actor(MemoryWorld.SessionA), id, new CorrectHandoffRequest("Continue with the right context.", [second.Id]), CancellationToken.None);
        var opening = await w.Receiver.OpenAsync(MemoryWorld.Actor(MemoryWorld.SessionB), id, CancellationToken.None);
        var staleAck = await w.Receiver.AcknowledgeAsync(MemoryWorld.Actor(MemoryWorld.SessionB), id, 1, CancellationToken.None);

        corrected.Value.Should().BeEquivalentTo(new { Id = id, Version = 2 });
        opening.Value.Should().BeEquivalentTo(new { Version = 2, Acknowledged = false, Objective = "Continue with the right context." });
        opening.Value!.Entries.Single().Id.Should().Be(second.Id);
        staleAck.Failure.Should().Be(Failure.Conflict);
        staleAck.Code.Should().Be("handoff.version_not_current");

        (await w.Receiver.AcknowledgeAsync(MemoryWorld.Actor(MemoryWorld.SessionB), id, 2, CancellationToken.None)).IsOk.Should().BeTrue();
        (await w.Receiver.OpenAsync(MemoryWorld.Actor(MemoryWorld.SessionB), id, CancellationToken.None)).Value!.Acknowledged.Should().BeTrue();
    }

    [Fact]
    public async Task Only_the_sender_corrects_a_handoff()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        var entry = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, "household", "Context.");
        var id = await SealAsync(w, MemoryWorld.SessionA, For(MemoryWorld.SessionB, "Continue.", entry));

        var outcome = await w.Sender.CorrectAsync(MemoryWorld.Actor(MemoryWorld.SessionB), id, new CorrectHandoffRequest("Changed.", [entry.Id]), CancellationToken.None);

        outcome.Failure.Should().Be(Failure.NotFound);
    }

    [Fact]
    public async Task Two_sessions_with_different_models_hand_work_back_and_forth()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        var request = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, MemoryWorld.SessionB, "Compare the two boiler quotes.");
        await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.PrivateNote, MemoryWorld.SessionA, "Session A scratch work.");
        var toB = await SealAsync(w, MemoryWorld.SessionA, For(MemoryWorld.SessionB, "Compare the quotes.", request));

        var atB = await w.Receiver.OpenAsync(MemoryWorld.Actor(MemoryWorld.SessionB), toB, CancellationToken.None);
        var result = await w.RecordAsync(MemoryWorld.SessionB, MemoryTypes.Result, MemoryWorld.SessionA, "Supplier two is 60 euros cheaper.");
        var toA = await SealAsync(w, MemoryWorld.SessionB, For(MemoryWorld.SessionA, "Review the comparison.", result));
        var atA = await w.Receiver.OpenAsync(MemoryWorld.Actor(MemoryWorld.SessionA), toA, CancellationToken.None);

        atB.Value!.Entries.Should().ContainSingle().Which.Body.Should().Be("Compare the two boiler quotes.");
        atA.Value!.Entries.Should().ContainSingle().Which.State.Should().Be(MemoryEntryStates.Proposal);
        atA.Value.Sender.Should().Be(MemoryWorld.SessionB);
    }
}
