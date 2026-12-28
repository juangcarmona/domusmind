using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Search;
using Microsoft.Extensions.Logging.Abstractions;

namespace DomusMind.Knowledge.Tests;

/// <summary>The scope resolver is the only creator of a permitted scope (ADR-0021 decision 4).</summary>
public sealed class ScopeResolverTests
{
    private static readonly KnowledgeCaller Caller = new(Guid.Parse("11111111-1111-1111-1111-111111111111"));

    private static ScopeResolver Resolver(params IPermittedVersionSource[] sources) =>
        new(sources, NullLogger<ScopeResolver>.Instance);

    [Fact]
    public async Task With_no_source_registered_the_scope_is_empty()
    {
        var scope = await Resolver().ResolveAsync(Caller, CancellationToken.None);

        scope.IsEmpty.Should().BeTrue();
    }

    [Fact]
    public async Task The_scope_holds_the_versions_each_owning_module_permits_for_this_caller()
    {
        var other = new KnowledgeCaller(Guid.NewGuid());
        var documents = new FakeVersionSource("documents", c =>
            c == Caller ? [new("documents", "boiler-contract", "v1")] : [new("documents", "salary-slip", "v1")]);
        var contacts = new FakeVersionSource("contacts", _ => [new("contacts", "plumber", "3")]);

        var scope = await Resolver(documents, contacts).ResolveAsync(Caller, CancellationToken.None);
        var otherScope = await Resolver(documents, contacts).ResolveAsync(other, CancellationToken.None);

        scope.Versions.Should().BeEquivalentTo([new PermittedVersion("documents", "boiler-contract", "v1"), new PermittedVersion("contacts", "plumber", "3")]);
        otherScope.Versions.Should().Contain(new PermittedVersion("documents", "salary-slip", "v1")).And.NotContain(v => v.SourceId == "boiler-contract");
    }

    [Fact]
    public async Task A_module_cannot_grant_versions_that_belong_to_another_module()
    {
        var documents = new FakeVersionSource("documents", _ => [new("documents", "boiler-contract", "v1"), new("contacts", "plumber", "3")]);

        var scope = await Resolver(documents).ResolveAsync(Caller, CancellationToken.None);

        scope.Versions.Should().Equal(new PermittedVersion("documents", "boiler-contract", "v1"));
    }

    [Fact]
    public async Task A_source_that_fails_contributes_nothing_and_the_others_still_apply()
    {
        var documents = new FakeVersionSource("documents", _ => [new("documents", "boiler-contract", "v1")]);

        var scope = await Resolver(new ThrowingVersionSource("contacts"), documents).ResolveAsync(Caller, CancellationToken.None);

        scope.Versions.Should().Equal(new PermittedVersion("documents", "boiler-contract", "v1"));
    }

    [Fact]
    public async Task The_same_version_named_twice_appears_once()
    {
        var documents = new FakeVersionSource("documents", _ => [new("documents", "boiler-contract", "v1"), new("documents", "boiler-contract", "v1")]);

        var scope = await Resolver(documents, documents).ResolveAsync(Caller, CancellationToken.None);

        scope.Versions.Should().HaveCount(1);
    }
}
