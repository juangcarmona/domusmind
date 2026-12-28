using DomusMind.Node.Actions;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Tests.Actions;

public sealed class FileIdempotencyStoreTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("node-idem-").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private static NodeResult Result(string key) => new("req", key, NodeResultStatus.Succeeded, null, new() { ["active"] = "active" },
        "node:node-a/restart-service", new DateTimeOffset(2026, 12, 24, 10, 0, 0, TimeSpan.Zero), new PolicyInfo("3", "abc"));

    [Fact]
    public void An_unknown_key_has_no_entry() => new FileIdempotencyStore(_dir).Get("never-seen").Should().BeNull();

    [Fact]
    public void Begin_leaves_an_entry_without_a_result()
    {
        var store = new FileIdempotencyStore(_dir);

        store.Begin("k1");

        store.Get("k1").Should().Be(new StoredAction(null));
    }

    [Fact]
    public void Complete_stores_the_result_and_a_new_store_instance_reads_it_back()
    {
        new FileIdempotencyStore(_dir).Begin("k1");
        new FileIdempotencyStore(_dir).Complete("k1", Result("k1"));

        var entry = new FileIdempotencyStore(_dir).Get("k1");

        entry!.Result.Should().BeEquivalentTo(Result("k1"));
    }

    [Fact]
    public void A_hostile_key_cannot_escape_the_state_directory()
    {
        var store = new FileIdempotencyStore(_dir);

        store.Begin("../../outside");

        Directory.GetFiles(_dir).Should().HaveCount(1);
        Directory.GetFiles(Path.GetFullPath(Path.Combine(_dir, "..", ".."))).Should().NotContain(f => f.EndsWith("outside"));
    }

    [Fact]
    public void A_corrupt_entry_reads_as_begun_without_a_result()
    {
        var store = new FileIdempotencyStore(_dir);
        store.Begin("k1");
        File.WriteAllText(Directory.GetFiles(_dir).Single(), "{ not json");

        store.Get("k1").Should().Be(new StoredAction(null));
    }
}
