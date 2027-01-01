using DomusMind.Api.Tests.Languages;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Chats.Contracts;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Modules.Operation.Recipes;
using DomusMind.Node.Policy;
using DomusMind.Node.Protocol;
using DomusMind.Node.Recipes;
using DomusMind.Node.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DomusMind.Api.Tests.Operation;

/// <summary>
/// The behaviours of maintenance recipes on PostgreSQL, with the recipe runner of the node program at the other end. A fake
/// service manager runs a synthetic recipe over a temporary folder.
/// </summary>
public sealed class MaintenanceRecipeBehaviours
{
    [Fact]
    public async Task The_operator_sees_what_a_recipe_would_remove_before_approving_it()
    {
        await using var world = await World.StartAsync();
        world.Folder("a"); world.Folder("b"); world.Folder("c"); world.Folder("notes", keep: "it has changes that were not saved");

        var plan = await world.PlanAsync("clean-folders");

        plan.Items.Where(i => i.Result == "Change").Select(i => i.Name).Should().Equal("a", "b", "c");
        plan.Items.Single(i => i.Result == "Kept").Should().BeEquivalentTo(new { Name = "notes", Reason = "it has changes that were not saved" });
        world.Folders().Should().HaveCount(4);
        (await world.Db.RecipeApprovals.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task An_approved_recipe_runs_every_night_without_asking_and_tells_the_operator()
    {
        await using var world = await World.StartAsync();
        var approval = await world.ApproveAsync("clean-folders", "03:00");
        approval.NextRunAt.Should().Be(new DateTimeOffset(2027, 1, 16, 2, 0, 0, TimeSpan.Zero), "the hour is the one of Madrid");
        world.Folder("finished"); world.Folder("notes", keep: "it has changes that were not saved");

        await world.WaitAsync(TimeSpan.FromHours(17));

        world.Folders().Should().Equal("notes");
        var notice = world.Notices.Should().ContainSingle().Subject;
        notice.RecipientUserId.Should().Be(World.Operator);
        notice.Text.Should().Contain("1 cambios hechos y 1 cosas conservadas").And.Contain("node-a");

        world.Folder("later");
        await world.WaitAsync(TimeSpan.FromHours(24));
        world.Folders().Should().Equal("notes");
        world.Notices.Should().HaveCount(2);

        await world.WaitAsync(TimeSpan.FromHours(24));
        world.Notices.Should().HaveCount(2, "a run with nothing to do stays silent");
        (await world.Db.RecipeRuns.CountAsync(r => r.Applies)).Should().Be(3, "and leaves its record");
    }

    [Fact]
    public async Task What_is_in_use_or_uncertain_stays_and_the_record_gives_the_reason_of_each()
    {
        await using var world = await World.StartAsync();
        var approval = await world.ApproveAsync("clean-folders", null);
        world.Folder("open", keep: "a process uses it"); world.Folder("unsure", keep: "it may not be saved elsewhere"); world.Folder("finished");

        var run = await new RunRecipe.Handler(world.Db, world.Time).Handle(new(approval.ApprovalId), default);
        await world.WaitAsync(TimeSpan.FromMinutes(1));

        world.Folders().Should().Equal("open", "unsure");
        (await new ReadRecipeRun.Handler(world.Db).Handle(new(run.RunId), default)).Items.Select(i => (i.Name, i.Result, i.Reason)).Should().BeEquivalentTo(
            [("finished", "Changed", "its work is finished"), ("open", "Kept", "a process uses it"), ("unsure", "Kept", "it may not be saved elsewhere")]);
    }

    [Fact]
    public async Task A_new_version_waits_for_its_approval_and_the_approved_one_keeps_running()
    {
        await using var world = await World.StartAsync();
        await world.ApproveAsync("clean-folders", "03:00");
        world.Install("clean-folders-3", version: "3", notes: "It also removes old images.");
        world.Folder("finished");

        await world.WaitAsync(TimeSpan.FromHours(17));

        world.Folders().Should().BeEmpty();
        (await world.Db.RecipeRuns.SingleAsync(r => r.Applies)).Folder.Should().Be("clean-folders");
        var listed = await world.ListAsync();
        listed.Recipes.Single(r => r.Folder == "clean-folders-3").Notes.Should().Be("It also removes old images.");
        listed.Approvals.Should().ContainSingle().Which.Version.Should().Be("2");

        await world.ApproveAsync("clean-folders-3", "03:00");
        (await world.ListAsync()).Approvals.Should().ContainSingle("the new version takes the place of the old one").Which.Version.Should().Be("3");
    }

    [Fact]
    public async Task A_recipe_whose_files_changed_after_the_approval_does_not_run()
    {
        await using var world = await World.StartAsync();
        await world.ApproveAsync("clean-folders", "03:00");
        world.Folder("finished");
        world.Edit("clean-folders");

        await world.WaitAsync(TimeSpan.FromHours(17));

        world.Folders().Should().Equal("finished");
        (await world.Db.RecipeRuns.SingleAsync(r => r.Applies)).Should().BeEquivalentTo(new { Outcome = "Refused", Reason = "recipe_changed" });
        world.Notices.Should().ContainSingle();
    }

    [Fact]
    public async Task A_run_that_would_go_beyond_its_limit_changes_nothing_and_tells_the_operator()
    {
        await using var world = await World.StartAsync();
        await world.ApproveAsync("clean-folders", "03:00");
        foreach (var name in new[] { "a", "b", "c", "d" }) world.Folder(name);

        await world.WaitAsync(TimeSpan.FromHours(17));

        world.Folders().Should().HaveCount(4);
        world.Notices.Should().ContainSingle().Which.Text.Should().Contain("había 4 cambios y el límite es 3");
    }

    [Fact]
    public async Task Stopping_all_agents_stops_the_schedule_until_the_operator_starts_it_again()
    {
        await using var world = await World.StartAsync();
        var approval = await world.ApproveAsync("clean-folders", "03:00");
        world.Folder("finished");
        await new RunRecipe.Handler(world.Db, world.Time).Handle(new(approval.ApprovalId), default);
        await new ScheduledMaintenance(world.Db, world.Time).StopAsync(Guid.NewGuid(), default);
        (await world.Db.RecipeApprovals.SingleAsync()).MayRun.Should().BeTrue("another household does not stop it");

        await new ScheduledMaintenance(world.Db, world.Time).StopAsync(World.Family, default);
        await world.WaitAsync(TimeSpan.FromHours(48));

        world.Folders().Should().Equal("finished");
        (await world.Db.RecipeRuns.SingleAsync(r => r.Applies)).Outcome.Should().Be("Missed", "the run that waited did not start either");

        await new ChangeRecipeApproval.Handler(world.Db, world.Time).Handle(new(approval.ApprovalId, Withdraw: false), default);
        await world.WaitAsync(TimeSpan.FromHours(17));
        world.Folders().Should().BeEmpty();
    }

    [Fact]
    public async Task A_withdrawn_approval_and_a_missing_one_never_start_a_run()
    {
        await using var world = await World.StartAsync();
        var approval = await world.ApproveAsync("clean-folders", null);
        approval.NextRunAt.Should().BeNull();
        world.Folder("finished");
        await new RunRecipe.Handler(world.Db, world.Time).Handle(new(approval.ApprovalId), default);
        await new ChangeRecipeApproval.Handler(world.Db, world.Time).Handle(new(approval.ApprovalId, Withdraw: true), default);
        var forged = await RecipeAuthority.QueueAsync(world.Db, world.NodeId, NodeCatalogue.RecipeApply,
            (await world.Db.Requests.FirstAsync(r => r.CapabilityId == NodeCatalogue.RecipeApply)).ParametersJson, null, world.Time.GetUtcNow(), default);
        await world.Db.SaveChangesAsync();

        await world.WaitAsync(TimeSpan.FromMinutes(2));

        world.Folders().Should().Equal("finished");
        (await world.Db.Requests.SingleAsync(r => r.Id == forged.Id)).State.Should().Be(RequestState.Cancelled);
        await FluentActions.Awaiting(() => new RunRecipe.Handler(world.Db, world.Time).Handle(new(approval.ApprovalId), default))
            .Should().ThrowAsync<OperationException>().WithMessage("recipe_not_approved");
    }

    [Fact]
    public async Task A_run_missed_by_the_machine_or_by_the_core_is_recorded_and_not_done_later()
    {
        await using var world = await World.StartAsync();
        await world.ApproveAsync("clean-folders", "03:00");
        world.Folder("finished");
        world.MachineOn = false;
        await world.WaitAsync(TimeSpan.FromHours(17));
        await world.WaitAsync(TimeSpan.FromHours(2));
        world.MachineOn = true;
        await world.WaitAsync(TimeSpan.FromMinutes(5));

        world.Folders().Should().Equal("finished");
        (await world.Db.RecipeRuns.SingleAsync(r => r.Applies)).Should().BeEquivalentTo(new { Outcome = "Missed", Reason = "machine_unavailable" });

        world.Time.Advance(TimeSpan.FromHours(26));
        await world.WaitAsync(TimeSpan.Zero);
        world.Folders().Should().Equal("finished");
        (await world.Db.RecipeRuns.OrderBy(r => r.CreatedAt).LastAsync()).Reason.Should().Be("core_unavailable");
    }

    [Fact]
    public async Task An_approval_needs_the_plan_of_the_installed_version_and_a_real_hour()
    {
        await using var world = await World.StartAsync();
        var plan = await world.PlanAsync("clean-folders");
        await world.Refused(plan.Run.Id, "25:00", "recipe_schedule_invalid");
        world.Time.Advance(TimeSpan.FromHours(25));
        await world.Refused(plan.Run.Id, null, "recipe_plan_needed");
        await world.Refused(Guid.NewGuid(), null, "request_not_found");
    }

    [Fact]
    public async Task The_record_of_a_run_is_removed_after_ninety_days_with_its_list()
    {
        await using var world = await World.StartAsync();
        var plan = await world.PlanAsync("clean-folders");
        world.Time.Advance(TimeSpan.FromDays(89));
        await world.WaitAsync(TimeSpan.Zero);
        (await world.Db.RecipeRuns.CountAsync()).Should().Be(1);
        world.Time.Advance(TimeSpan.FromDays(2));

        await world.WaitAsync(TimeSpan.Zero);

        (await world.Db.RecipeRuns.CountAsync()).Should().Be(0);
        (await world.Db.Observations.CountAsync(o => o.CapabilityId == NodeCatalogue.RecipePlan)).Should().Be(0);
        plan.Run.Id.Should().NotBeEmpty();
    }

    /// <summary>One household whose operator has one enrolled machine with a recipe that removes folders, three at most.</summary>
    private sealed class World : IAsyncDisposable, IUserFamilyAccessReader, ICurrentUser, IChatPublications
    {
        public static readonly Guid Family = Guid.NewGuid();
        public static readonly Guid Operator = Guid.NewGuid();
        private readonly string root = Directory.CreateTempSubdirectory("dm-maintenance-").FullName;
        private readonly string name = $"recipes_{Guid.NewGuid():N}";
        private readonly InMemoryStore keys = new();
        private readonly FakeUnitControl units = new();
        private string admin = "";

        public FakeTime Time { get; } = new(new DateTimeOffset(2027, 1, 15, 9, 0, 0, TimeSpan.Zero));
        public OperationDbContext Db { get; private set; } = null!;
        public Guid NodeId { get; private set; }
        public bool MachineOn { get; set; } = true;
        public List<AgentNotice> Notices { get; } = [];

        public static async Task<World> StartAsync()
        {
            var world = new World { admin = await PostgreSqlServer.AdminConnectionStringAsync() };
            await world.ExecuteAsync($"CREATE DATABASE \"{world.name}\"");
            world.Db = new(OperationPersistence.Options(new NpgsqlConnectionStringBuilder(world.admin) { Database = world.name }.ConnectionString));
            await world.Db.Database.MigrateAsync();
            await CapabilitySeeder.SeedAsync(world.Db, default);
            var options = Microsoft.Extensions.Options.Options.Create(new OperationOptions());
            world.NodeId = (await new RegisterNode.Handler(world.Db, world.Time).Handle(new("node-a"), default)).NodeId;
            var token = await new CreateEnrolmentToken.Handler(world.Db, world.Time, options).Handle(new(world.NodeId), default);
            await new Enrol.Handler(world.Db, world.Time).Handle(new(token.Token, "node-a", OperationFixture.FingerprintA), default);
            foreach (var capability in await world.Db.Capabilities.Where(c => c.Id.StartsWith("recipe-")).ToListAsync())
                await new GrantCapability.Handler(world.Db, world.Time).Handle(new(world.NodeId, capability.Id, capability.DefinitionHash, "operator"), default);
            Directory.CreateDirectory(Path.Combine(world.root, "work"));
            world.units.OnRun = world.RunUnit;
            world.Install("clean-folders", version: "2");
            return world;
        }

        public void Install(string folder, string version, string? notes = null)
        {
            var target = Directory.CreateDirectory(Path.Combine(root, "recipes", folder)).FullName;
            File.WriteAllText(Path.Combine(target, "run"), $"synthetic program {version}");
            File.WriteAllText(Path.Combine(target, "manifest.json"), System.Text.Json.JsonSerializer.Serialize(
                new { name = "clean-folders", version, title = "Quitar carpetas terminadas", maximumChanges = 3, notes }));
            Directory.CreateDirectory(Path.Combine(root, "reports", folder));
            allowed[folder] = InstalledRecipe.Load(Path.Combine(root, "recipes"), folder)!.Digest;
        }

        private readonly Dictionary<string, string> allowed = [];

        public void Edit(string folder) => File.AppendAllText(Path.Combine(root, "recipes", folder, "run"), " edited");

        public void Folder(string folder, string? keep = null)
        {
            Directory.CreateDirectory(Path.Combine(root, "work", folder));
            if (keep is not null) File.WriteAllText(Path.Combine(root, "work", folder, "keep"), keep);
        }

        public IEnumerable<string?> Folders() => Directory.GetDirectories(Path.Combine(root, "work")).Select(Path.GetFileName).Order();

        /// <summary>What the two units of the synthetic recipe do.</summary>
        private bool RunUnit(string unit)
        {
            var applies = unit.StartsWith("domusmind-recipe-apply@", StringComparison.Ordinal);
            var recipe = unit[(unit.IndexOf('@') + 1)..^".service".Length];
            var items = Folders().Select(folder =>
            {
                var path = Path.Combine(root, "work", folder!);
                if (File.Exists(Path.Combine(path, "keep"))) return new RecipeItem(folder!, RecipeItemResult.Kept, File.ReadAllText(Path.Combine(path, "keep")));
                if (applies) Directory.Delete(path);
                return new RecipeItem(folder!, applies ? RecipeItemResult.Changed : RecipeItemResult.Change, "its work is finished");
            }).ToList();
            File.WriteAllText(Path.Combine(root, "reports", recipe, (applies ? "apply" : "plan") + ".json"),
                System.Text.Json.JsonSerializer.Serialize(new RecipeReport(items), NodeProtocolJson.Default.RecipeReport));
            return true;
        }

        /// <summary>Time passes, the core makes its pass, the machine calls and answers, and the core reads the answer.</summary>
        public async Task WaitAsync(TimeSpan time)
        {
            Time.Advance(time);
            await TickAsync();
            if (MachineOn) await CallAsync();
            await TickAsync();
        }

        private async Task TickAsync()
        {
            await new RecipeEngine(Db, Time, new Households(), this).TickAsync(default);
            Db.ChangeTracker.Clear();
        }

        private async Task CallAsync()
        {
            var policy = new PolicyState(new NodePolicy("1", [new("recipe-list", new()), .. Entries("recipe-plan")], [.. Entries("recipe-apply")]), new PolicyInfo("1", "ab12"));
            var runner = new RecipeRunner(units, keys, Samples.Reporter(), TimeProvider.System, Path.Combine(root, "recipes"), Path.Combine(root, "reports"));
            var claimed = await new ClaimRequests.Handler(Db, Time, Microsoft.Extensions.Options.Options.Create(new OperationOptions())).Handle(new(NodeId), default);
            foreach (var request in claimed.Requests)
                await new ReportResult.Handler(Db, Time).Handle(new(NodeId, await runner.RunAsync(request, policy, default)), default);
        }

        private IEnumerable<PolicyEntry> Entries(string capability) =>
            allowed.Select(entry => new PolicyEntry(capability, new() { ["recipe"] = entry.Key, ["digest"] = entry.Value }));

        public async Task<ListRecipes.RecipeNodeModel> ListAsync()
        {
            await new RefreshRecipes.Handler(Db, Time).Handle(new(NodeId), default);
            await CallAsync();
            return (await new ListRecipes.Handler(Db).Handle(new(), default)).Single();
        }

        public async Task<ReadRecipeRun.RecipeRunDetailModel> PlanAsync(string folder)
        {
            await ListAsync();
            var run = await new PlanRecipe.Handler(Db, Time).Handle(new(NodeId, folder), default);
            await WaitAsync(TimeSpan.FromSeconds(30));
            return await new ReadRecipeRun.Handler(Db).Handle(new(run.RunId), default);
        }

        public async Task<ApproveRecipe.RecipeApproved> ApproveAsync(string folder, string? runAt) =>
            await Approval((await PlanAsync(folder)).Run.Id, runAt);

        private Task<ApproveRecipe.RecipeApproved> Approval(Guid plan, string? runAt) =>
            new ApproveRecipe.Handler(Db, Time, this, this, new Households()).Handle(new(plan, runAt), default);

        public Task Refused(Guid plan, string? runAt, string code) =>
            FluentActions.Awaiting(() => Approval(plan, runAt)).Should().ThrowAsync<OperationException>().WithMessage(code);

        public Guid? UserId => Operator;
        public string? Email => null;
        public bool IsAuthenticated => true;
        public IReadOnlyCollection<string> Roles => [];
        public Task<Guid?> GetFamilyIdForUserAsync(Guid userId, CancellationToken cancellationToken = default) => Task.FromResult<Guid?>(userId == Operator ? Family : null);
        public Task<bool> HasNoticeAsync(Guid householdId, string deliveryKey, CancellationToken cancellationToken) => Task.FromResult(false);

        public Task<NoticeOutcome> PublishNoticeAsync(AgentNotice notice, CancellationToken cancellationToken)
        {
            Notices.Add(notice);
            return Task.FromResult(NoticeOutcome.Delivered);
        }

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            PostgreSqlServer.ClearPool(new NpgsqlConnectionStringBuilder(admin) { Database = name }.ConnectionString);
            await ExecuteAsync($"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)");
            Directory.Delete(root, recursive: true);
        }

        private async Task ExecuteAsync(string sql)
        {
            await using var connection = new NpgsqlConnection(admin);
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand(sql, connection);
            await command.ExecuteNonQueryAsync();
        }
    }

    private sealed class Households : IHouseholdReader
    {
        public Task<HouseholdSettings?> GetSettingsAsync(Guid familyId, CancellationToken cancellationToken) =>
            Task.FromResult<HouseholdSettings?>(new("Europe/Madrid", null, "es", null));
        public Task<IReadOnlyList<HouseholdMember>?> GetMembersAsync(Guid familyId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HouseholdMember?> FindMemberAsync(Guid familyId, Guid memberId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HouseholdMember?> FindMemberAsync(Guid memberId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HouseholdMember?> FindMemberByAccountAsync(Guid familyId, Guid userId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<HouseholdMember?> FindMemberByAccountAsync(Guid userId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<bool> HasMemberAsync(Guid familyId, Guid memberId, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
