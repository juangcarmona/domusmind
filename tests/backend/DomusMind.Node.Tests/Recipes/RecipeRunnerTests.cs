using System.Diagnostics;
using DomusMind.Node.Policy;
using DomusMind.Node.Protocol;
using DomusMind.Node.Recipes;
using DomusMind.Node.Tests.Support;

namespace DomusMind.Node.Tests.Recipes;

public sealed class RecipeRunnerTests : IDisposable
{
    private const string Name = "clean-folders";
    private readonly string _root = Directory.CreateTempSubdirectory("dm-recipes-").FullName;
    private readonly FakeUnitControl _units = new();
    private readonly InMemoryStore _store = new();
    private readonly string _digest;

    public RecipeRunnerTests()
    {
        Directory.CreateDirectory(Path.Combine(_root, "recipes", Name));
        Directory.CreateDirectory(Path.Combine(_root, "reports", Name));
        File.WriteAllText(Path.Combine(_root, "recipes", Name, "run"), "#!/bin/sh\n");
        File.WriteAllText(Path.Combine(_root, "recipes", Name, "manifest.json"),
            $$"""{"name":"{{Name}}","version":"2","title":"Remove finished work folders","maximumChanges":3}""");
        _digest = Installed()!.Digest;
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private InstalledRecipe? Installed() => InstalledRecipe.Load(Path.Combine(_root, "recipes"), Name);

    private Dictionary<string, string> Arguments() => new() { ["recipe"] = Name, ["digest"] = _digest };

    private PolicyState Policy() => new(new NodePolicy("4", [new("recipe-list", new()), new("recipe-plan", Arguments())],
        [new("recipe-apply", Arguments())]), new PolicyInfo("4", new string('b', 64)));

    private Task<NodeResult> RunAsync(string capability, string key = "key-1") =>
        new RecipeRunner(_units, _store, Samples.Reporter(), TimeProvider.System, Path.Combine(_root, "recipes"), Path.Combine(_root, "reports"))
            .RunAsync(Samples.Request(capability, capability == "recipe-list" ? new() : Arguments(), key), Policy(), default);

    private void Writes(string plan, string? apply = null) => _units.OnRun = unit =>
    {
        var operation = unit.StartsWith("domusmind-recipe-plan@", StringComparison.Ordinal) ? "plan" : "apply";
        File.WriteAllText(Path.Combine(_root, "reports", Name, operation + ".json"), operation == "plan" ? plan : apply!);
        return true;
    };

    private static string Items(params (string Name, string Result)[] items) =>
        "{\"items\":[" + string.Join(',', items.Select(i => $$"""{"name":"{{i.Name}}","result":"{{i.Result}}","reason":"a reason"}""")) + "]}";

    [Fact]
    public async Task A_plan_says_what_would_change_and_what_stays_and_starts_only_the_plan_unit()
    {
        Writes(Items(("one", "Change"), ("two", "Kept")));

        var result = await RunAsync("recipe-plan");

        result.Status.Should().Be(NodeResultStatus.Succeeded);
        RecipeProtocol.ParseReport(result.Values["report"])!.Items.Select(i => (i.Name, i.Result, i.Reason))
            .Should().Equal(("one", RecipeItemResult.Change, "a reason"), ("two", RecipeItemResult.Kept, "a reason"));
        _units.Ran.Should().Equal($"domusmind-recipe-plan@{Name}.service");
    }

    [Fact]
    public async Task A_run_plans_again_applies_once_and_a_repeated_key_does_not_run_twice()
    {
        Writes(Items(("one", "Change")), Items(("one", "Changed")));

        var first = await RunAsync("recipe-apply");
        var second = await RunAsync("recipe-apply");

        first.Status.Should().Be(NodeResultStatus.Succeeded);
        second.Should().BeEquivalentTo(first);
        _units.Ran.Should().Equal($"domusmind-recipe-plan@{Name}.service", $"domusmind-recipe-apply@{Name}.service");
    }

    [Fact]
    public async Task A_run_with_more_changes_than_its_limit_stops_before_it_changes_anything()
    {
        Writes(Items(("a", "Change"), ("b", "Change"), ("c", "Change"), ("d", "Change")));

        var result = await RunAsync("recipe-apply");

        (result.Status, result.ReasonCode).Should().Be((NodeResultStatus.Failed, "over_limit"));
        result.Values.Should().ContainKey("report");
        _units.Ran.Should().Equal($"domusmind-recipe-plan@{Name}.service");
    }

    [Fact]
    public async Task A_run_with_nothing_to_change_does_not_apply()
    {
        Writes(Items(("one", "Kept")));

        var result = await RunAsync("recipe-apply");

        (result.Status, result.ReasonCode).Should().Be((NodeResultStatus.Succeeded, "nothing_to_do"));
        _units.Ran.Should().ContainSingle();
    }

    [Theory]
    [InlineData("run", "#!/bin/sh\nrm -r /\n")]
    [InlineData("helper", "a new file")]
    public async Task A_recipe_that_is_not_the_one_in_the_policy_does_not_start(string file, string content)
    {
        File.WriteAllText(Path.Combine(_root, "recipes", Name, file), content);

        foreach (var capability in new[] { "recipe-plan", "recipe-apply" })
        {
            var result = await RunAsync(capability);
            (result.Status, result.ReasonCode).Should().Be((NodeResultStatus.Refused, "recipe_changed"));
        }

        _units.Ran.Should().BeEmpty();
        var listed = RecipeProtocol.ParseRecipes((await RunAsync("recipe-list")).Values["recipes"])!.Single();
        (listed.Allowed, listed.Digest == _digest).Should().Be((false, false));
    }

    [Fact]
    public async Task The_machine_lists_its_recipes_with_the_digest_that_its_policy_allows()
    {
        var listed = RecipeProtocol.ParseRecipes((await RunAsync("recipe-list")).Values["recipes"]);

        listed.Should().Equal(new RecipeDescription(Name, Name, "2", "Remove finished work folders", null, _digest, 3, true));
    }

    [Fact]
    public async Task An_old_report_is_no_answer_and_an_unknown_outcome_is_not_repeated()
    {
        var report = Path.Combine(_root, "reports", Name, "plan.json");
        File.WriteAllText(report, Items(("one", "Change")));
        File.SetLastWriteTimeUtc(report, DateTime.UtcNow.AddMinutes(-5));
        (await RunAsync("recipe-plan")).ReasonCode.Should().Be("plan_failed");

        Writes(Items(("one", "Change")), "not json");
        (await RunAsync("recipe-apply")).Status.Should().Be(NodeResultStatus.Unknown);
        _units.Ran.Clear();
        (await RunAsync("recipe-apply")).Status.Should().Be(NodeResultStatus.Unknown);
        _units.Ran.Should().BeEmpty();
    }

    [Fact]
    public void A_folder_with_a_link_is_not_a_recipe()
    {
        if (OperatingSystem.IsWindows()) return;
        File.CreateSymbolicLink(Path.Combine(_root, "recipes", Name, "other"), "/etc/hosts");

        Installed().Should().BeNull();
    }

    [Fact]
    public void The_example_recipe_plans_without_changes_and_applies_only_what_its_plan_lists()
    {
        if (!OperatingSystem.IsLinux()) return;
        var folder = Directory.CreateDirectory(Path.Combine(_root, "example")).FullName;
        foreach (var (name, days) in new[] { ("old.txt", 40), ("later.txt", 40), ("new.txt", 1) })
        {
            File.WriteAllText(Path.Combine(folder, name), "text");
            File.SetLastWriteTimeUtc(Path.Combine(folder, name), DateTime.UtcNow.AddDays(-days));
        }

        var source = Path.Combine(Root(), "deploy", "node", "recipes", "example");
        InstalledRecipe.Load(Path.GetDirectoryName(source)!, "example").Should().NotBeNull();
        var program = Path.Combine(_root, "run.py");
        File.WriteAllText(program, File.ReadAllText(Path.Combine(source, "run")).Replace("/var/tmp/domusmind-example", folder, StringComparison.Ordinal));

        var plan = Python(program, "plan");
        RecipeProtocol.ParseReport(plan)!.Items.Where(i => i.Result == RecipeItemResult.Change).Select(i => i.Name).Should().Equal("later.txt", "old.txt");
        Directory.GetFiles(folder).Should().HaveCount(3);

        var planFile = Path.Combine(_root, "plan.json");
        File.WriteAllText(planFile, plan);
        File.SetLastWriteTimeUtc(Path.Combine(folder, "later.txt"), DateTime.UtcNow);
        RecipeProtocol.ParseReport(Python(program, "apply", planFile))!.Items.Select(i => (i.Name, i.Result))
            .Should().Equal(("later.txt", RecipeItemResult.Kept), ("old.txt", RecipeItemResult.Changed));
        Directory.GetFiles(folder).Select(Path.GetFileName).Should().BeEquivalentTo("later.txt", "new.txt");
    }

    private static string Python(params string[] arguments)
    {
        using var process = Process.Start(new ProcessStartInfo("python3", arguments) { RedirectStandardOutput = true })!;
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        process.ExitCode.Should().Be(0);
        return output;
    }

    private static string Root()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder!.FullName, "DomusMind.slnx"))) folder = folder.Parent;
        return folder.FullName;
    }
}
