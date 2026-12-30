using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Memory;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Knowledge.Tests;

/// <summary>Memory types, ownership, audience, lifetime, provenance and the proposal-then-accepted rule (BR-MEMORY-IS-NOT-AUTHORITY, FR-AGENT-MEMORY).</summary>
[Collection(ServerCollection.Name)]
public sealed class MemoryRulesTests(TestServer server)
{
    private static readonly MemorySourceRef SwimmingNote = new("agenda", "swimming-lesson", "v1");

    [Fact]
    public async Task A_recorded_entry_carries_owner_audience_end_date_and_type()
    {
        await using var w = await MemoryWorld.CreateAsync(server);

        var entry = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, MemoryActors.Household, "The shopping list is in progress.");

        entry.Should().BeEquivalentTo(new
        {
            Type = MemoryTypes.SessionContext, Owner = MemoryWorld.SessionA, Audience = MemoryActors.Household,
            State = MemoryEntryStates.Accepted, ExpiresAt = w.InDays(30), Body = "The shopping list is in progress.",
        });
    }

    [Theory]
    [InlineData("memo", "household", "text", 30, "memory.type_unknown")]
    [InlineData(MemoryTypes.Result, "everyone", "text", 30, "memory.audience_invalid")]
    [InlineData(MemoryTypes.Result, "household", "   ", 30, "memory.body_required")]
    [InlineData(MemoryTypes.Result, "household", "text", -1, "memory.end_date_in_the_past")]
    [InlineData(MemoryTypes.PrivateNote, "household", "text", 30, "memory.private_note_audience")]
    public async Task An_invalid_entry_is_refused_with_a_code(string type, string audience, string body, int days, string code)
    {
        await using var w = await MemoryWorld.CreateAsync(server);

        var outcome = await w.Entries.RecordAsync(MemoryWorld.Actor(MemoryWorld.SessionA), new RecordMemoryRequest(type, audience, body, w.InDays(days), null), CancellationToken.None);

        outcome.Failure.Should().Be(Failure.Invalid);
        outcome.Code.Should().Be(code);
    }

    [Fact]
    public async Task A_body_over_the_limit_is_refused()
    {
        await using var w = await MemoryWorld.CreateAsync(server);

        var outcome = await w.Entries.RecordAsync(MemoryWorld.Actor(MemoryWorld.SessionA),
            new RecordMemoryRequest(MemoryTypes.Result, "household", new string('x', MemoryEntries.MaxBodyLength + 1), w.InDays(5), null), CancellationToken.None);

        outcome.Code.Should().Be("memory.body_too_long");
    }

    [Fact]
    public async Task The_owner_must_be_a_named_actor()
    {
        await using var w = await MemoryWorld.CreateAsync(server);

        var outcome = await w.Entries.RecordAsync(MemoryWorld.Actor("somebody"), new RecordMemoryRequest(MemoryTypes.Result, "household", "text", w.InDays(5), null), CancellationToken.None);

        outcome.Code.Should().Be("memory.owner_invalid");
    }

    [Fact]
    public async Task A_source_names_module_record_and_version_together_or_not_at_all()
    {
        await using var w = await MemoryWorld.CreateAsync(server);

        var half = await w.Entries.RecordAsync(MemoryWorld.Actor(MemoryWorld.SessionA),
            new RecordMemoryRequest(MemoryTypes.Result, "household", "text", w.InDays(5), new MemorySourceRef("agenda", "", "v1")), CancellationToken.None);

        half.Code.Should().Be("memory.source_incomplete");
    }

    [Fact]
    public async Task A_private_note_is_readable_only_by_its_owner()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        var note = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.PrivateNote, MemoryWorld.SessionA, "Try the second supplier first.");

        var own = await w.Reader.ReadAsync(MemoryWorld.Actor(MemoryWorld.SessionA), note.Id, CancellationToken.None);
        var other = await w.Reader.ReadAsync(MemoryWorld.Actor(MemoryWorld.SessionB), note.Id, CancellationToken.None);
        var member = await w.Reader.ReadAsync(MemoryWorld.Actor(MemoryWorld.AliceActor), note.Id, CancellationToken.None);
        var listedForOther = await w.Reader.ListAsync(MemoryWorld.Actor(MemoryWorld.SessionB), null, CancellationToken.None);

        own.Value!.Body.Should().Be("Try the second supplier first.");
        other.Failure.Should().Be(Failure.NotFound);
        member.Failure.Should().Be(Failure.NotFound);
        listedForOther.Should().BeEmpty();
    }

    [Fact]
    public async Task An_entry_for_one_audience_is_readable_by_that_audience_and_its_owner_only()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        var entry = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, MemoryWorld.SessionB, "Context for B.");

        (await w.Reader.ReadAsync(MemoryWorld.Actor(MemoryWorld.SessionB), entry.Id, CancellationToken.None)).IsOk.Should().BeTrue();
        (await w.Reader.ReadAsync(MemoryWorld.Actor(MemoryWorld.SessionA), entry.Id, CancellationToken.None)).IsOk.Should().BeTrue();
        (await w.Reader.ReadAsync(MemoryWorld.Actor(MemoryWorld.SessionC), entry.Id, CancellationToken.None)).Failure.Should().Be(Failure.NotFound);
    }

    [Theory]
    [InlineData(MemoryTypes.Decision)]
    [InlineData(MemoryTypes.Result)]
    public async Task Decisions_and_results_start_as_proposals(string type)
    {
        await using var w = await MemoryWorld.CreateAsync(server);

        var entry = await w.RecordAsync(MemoryWorld.SessionA, type, "household", "Book the cheaper boiler service.");

        entry.State.Should().Be(MemoryEntryStates.Proposal);
        entry.AcceptedVersion.Should().BeNull();
        entry.AcceptedBy.Should().BeNull();
    }

    [Fact]
    public async Task A_person_with_authority_accepts_the_exact_version()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        var proposal = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.Decision, "household", "Book the cheaper boiler service.");

        var accepted = await w.Entries.AcceptAsync(MemoryWorld.Actor(MemoryWorld.AliceActor), proposal.Id, proposal.Version, CancellationToken.None);

        accepted.Value.Should().BeEquivalentTo(new { State = MemoryEntryStates.Accepted, AcceptedVersion = proposal.Version, AcceptedBy = MemoryWorld.AliceActor });
    }

    [Fact]
    public async Task A_member_without_authority_cannot_accept()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        var proposal = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.Result, "household", "The quote is 420 euros.");

        var outcome = await w.Entries.AcceptAsync(MemoryWorld.Actor(MemoryWorld.BrianActor, "Child"), proposal.Id, proposal.Version, CancellationToken.None);

        outcome.Failure.Should().Be(Failure.Forbidden);
        (await w.Reader.ReadAsync(MemoryWorld.Actor(MemoryWorld.AliceActor), proposal.Id, CancellationToken.None)).Value!.State.Should().Be(MemoryEntryStates.Proposal);
    }

    [Fact]
    public async Task Accepting_a_version_that_is_not_current_is_a_conflict()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        var proposal = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.Decision, "household", "Book the cheaper boiler service.");
        await w.Entries.EditAsync(MemoryWorld.Actor(MemoryWorld.SessionA), proposal.Id, "Book the boiler service with the longer warranty.", CancellationToken.None);

        var outcome = await w.Entries.AcceptAsync(MemoryWorld.Actor(MemoryWorld.AliceActor), proposal.Id, proposal.Version, CancellationToken.None);

        outcome.Failure.Should().Be(Failure.Conflict);
    }

    [Fact]
    public async Task Editing_an_accepted_decision_makes_a_new_proposal()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        var proposal = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.Decision, "household", "Book the cheaper boiler service.");
        await w.Entries.AcceptAsync(MemoryWorld.Actor(MemoryWorld.AliceActor), proposal.Id, proposal.Version, CancellationToken.None);

        var edited = await w.Entries.EditAsync(MemoryWorld.Actor(MemoryWorld.SessionA), proposal.Id, "Book the boiler service with the longer warranty.", CancellationToken.None);

        edited.Value.Should().BeEquivalentTo(new { State = MemoryEntryStates.Proposal, Version = proposal.Version + 1, AcceptedVersion = (int?)null, AcceptedBy = (string?)null });
    }

    [Fact]
    public async Task Only_the_owner_edits_and_only_decisions_and_results()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        var decision = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.Decision, "household", "Book the cheaper boiler service.");
        var context = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, "household", "Context.");

        (await w.Entries.EditAsync(MemoryWorld.Actor(MemoryWorld.SessionB), decision.Id, "Changed.", CancellationToken.None)).Failure.Should().Be(Failure.NotFound);
        (await w.Entries.EditAsync(MemoryWorld.Actor(MemoryWorld.SessionA), context.Id, "Changed.", CancellationToken.None)).Code.Should().Be("memory.type_not_editable");
    }

    [Fact]
    public async Task Only_a_decision_or_result_can_be_accepted()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        var context = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, "household", "Context.");

        var outcome = await w.Entries.AcceptAsync(MemoryWorld.Actor(MemoryWorld.AliceActor), context.Id, context.Version, CancellationToken.None);

        outcome.Code.Should().Be("memory.type_not_acceptable");
    }

    [Fact]
    public async Task An_expired_entry_is_absent_on_read_and_purged()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        var entry = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, "household", "Short lived.", days: 2);
        var kept = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, "household", "Long lived.", days: 90);
        w.Clock.Advance(TimeSpan.FromDays(3));

        var read = await w.Reader.ReadAsync(MemoryWorld.Actor(MemoryWorld.SessionA), entry.Id, CancellationToken.None);
        var listed = await w.Reader.ListAsync(MemoryWorld.Actor(MemoryWorld.SessionA), null, CancellationToken.None);

        read.Failure.Should().Be(Failure.NotFound);
        listed.Select(e => e.Id).Should().Equal(kept.Id);
        (await w.Db.MemoryEntries.CountAsync()).Should().Be(1, "the read purged the expired entry");
    }

    [Fact]
    public async Task Purging_removes_expired_entries_that_nobody_reads()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, "household", "Short lived.", days: 2);
        await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, "household", "Long lived.", days: 90);
        w.Clock.Advance(TimeSpan.FromDays(3));

        var purged = await w.Entries.PurgeExpiredAsync(CancellationToken.None);

        purged.Should().Be(1);
        (await w.Db.MemoryEntries.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task An_entry_whose_source_version_changed_is_marked_to_be_checked_again_and_not_returned_as_usable()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        w.Agenda.Current["swimming-lesson"] = "v1";
        var note = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, "household", "Swimming is on Mondays.", source: SwimmingNote);
        (await w.Reader.ReadAsync(MemoryWorld.Actor(MemoryWorld.SessionA), note.Id, CancellationToken.None)).Value!.Body.Should().NotBeNull();

        w.Agenda.Current["swimming-lesson"] = "v2";
        var read = await w.Reader.ReadAsync(MemoryWorld.Actor(MemoryWorld.SessionA), note.Id, CancellationToken.None);
        var listed = await w.Reader.ListAsync(MemoryWorld.Actor(MemoryWorld.SessionA), null, CancellationToken.None);

        read.Value.Should().BeEquivalentTo(new { State = MemoryEntryStates.CheckAgain, Body = (string?)null });
        listed.Single().Body.Should().BeNull();
        (await w.Db.MemoryEntries.AsNoTracking().SingleAsync()).State.Should().Be(MemoryEntryStates.CheckAgain, "the mark is stored");
    }

    [Fact]
    public async Task An_entry_whose_source_was_removed_is_marked_to_be_checked_again()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        w.Agenda.Current["swimming-lesson"] = "v1";
        var note = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, "household", "Swimming is on Mondays.", source: SwimmingNote);
        w.Agenda.Current.Remove("swimming-lesson");

        var read = await w.Reader.ReadAsync(MemoryWorld.Actor(MemoryWorld.SessionA), note.Id, CancellationToken.None);

        read.Value!.State.Should().Be(MemoryEntryStates.CheckAgain);
    }

    [Fact]
    public async Task An_entry_with_an_unchanged_source_stays_usable()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        w.Agenda.Current["swimming-lesson"] = "v1";
        var note = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, "household", "Swimming is on Mondays.", source: SwimmingNote);

        var read = await w.Reader.ReadAsync(MemoryWorld.Actor(MemoryWorld.SessionA), note.Id, CancellationToken.None);

        read.Value.Should().BeEquivalentTo(new { State = MemoryEntryStates.Accepted, Body = "Swimming is on Mondays." });
    }

    [Fact]
    public async Task An_owning_module_that_cannot_answer_makes_the_entry_unusable_for_that_read_without_changing_it()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        w.Agenda.Current["swimming-lesson"] = "v1";
        var note = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, "household", "Swimming is on Mondays.", source: SwimmingNote);
        w.Agenda.Fail = true;

        var down = await w.Reader.ReadAsync(MemoryWorld.Actor(MemoryWorld.SessionA), note.Id, CancellationToken.None);
        w.Agenda.Fail = false;
        var back = await w.Reader.ReadAsync(MemoryWorld.Actor(MemoryWorld.SessionA), note.Id, CancellationToken.None);

        down.Value!.Body.Should().BeNull();
        back.Value!.Body.Should().Be("Swimming is on Mondays.");
    }

    [Fact]
    public async Task A_source_from_a_module_with_no_version_contract_is_unusable()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        var note = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, "household", "From a module nobody can check.", source: new MemorySourceRef("contacts", "plumber", "v1"));

        var read = await w.Reader.ReadAsync(MemoryWorld.Actor(MemoryWorld.SessionA), note.Id, CancellationToken.None);

        read.Value!.Body.Should().BeNull();
    }

    [Fact]
    public async Task Listing_and_reading_work_without_any_model()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.Result, "household", "The quote is 420 euros.");
        await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.Decision, "household", "Book the cheaper service.");

        var all = await w.Reader.ListAsync(MemoryWorld.Actor(MemoryWorld.AliceActor), null, CancellationToken.None);
        var results = await w.Reader.ListAsync(MemoryWorld.Actor(MemoryWorld.AliceActor), MemoryTypes.Result, CancellationToken.None);

        all.Should().HaveCount(2);
        results.Should().ContainSingle().Which.Type.Should().Be(MemoryTypes.Result);
    }

    [Fact]
    public async Task The_owner_withdraws_an_entry_and_a_member_who_can_read_it_may_too()
    {
        await using var w = await MemoryWorld.CreateAsync(server);
        var mine = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, "household", "One.");
        var shared = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.SessionContext, "household", "Two.");
        var secret = await w.RecordAsync(MemoryWorld.SessionA, MemoryTypes.PrivateNote, MemoryWorld.SessionA, "Three.");

        (await w.Entries.WithdrawAsync(MemoryWorld.Actor(MemoryWorld.SessionB), mine.Id, CancellationToken.None)).Failure.Should().Be(Failure.Forbidden);
        (await w.Entries.WithdrawAsync(MemoryWorld.Actor(MemoryWorld.SessionA), mine.Id, CancellationToken.None)).Failure.Should().Be(Failure.Forbidden);
        (await w.Entries.WithdrawAsync(MemoryWorld.Actor(MemoryWorld.AliceActor), mine.Id, CancellationToken.None)).IsOk.Should().BeTrue();
        (await w.Entries.WithdrawAsync(MemoryWorld.Actor(MemoryWorld.BrianActor), shared.Id, CancellationToken.None)).IsOk.Should().BeTrue();
        (await w.Entries.WithdrawAsync(MemoryWorld.Actor(MemoryWorld.BrianActor), secret.Id, CancellationToken.None)).Failure.Should().Be(Failure.NotFound);
        (await w.Db.MemoryEntries.CountAsync()).Should().Be(1);
    }
}
