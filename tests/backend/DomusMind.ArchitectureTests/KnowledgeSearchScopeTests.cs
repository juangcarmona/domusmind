using System.Text.RegularExpressions;

namespace DomusMind.ArchitectureTests;

/// <summary>BR-SEARCH-ONLY-WITHIN-SCOPE (ADR-0021 decision 4): only the scope resolver creates a permitted scope.</summary>
public sealed partial class KnowledgeSearchScopeTests
{
    private static readonly string KnowledgeDir = Path.Combine(RepositoryPaths.Backend, "DomusMind.Modules.Knowledge");

    private static string[] KnowledgeSources() => RepositoryPaths.SourceFiles(KnowledgeDir).ToArray();

    [GeneratedRegex(@"new\s+PermittedScope\s*\(|new\s*\(\s*\w+\s*\)\s*;\s*//\s*PermittedScope")]
    private static partial Regex ScopeCreation();

    [Fact]
    public void The_scan_sees_the_module_and_the_scope_type()
    {
        KnowledgeSources().Length.Should().BeGreaterThan(10, "a scan over zero files would pass vacuously");
        KnowledgeSources().Should().Contain(f => f.EndsWith("PermittedScope.cs", StringComparison.Ordinal));
        KnowledgeSources().Should().Contain(f => f.EndsWith("ScopeResolver.cs", StringComparison.Ordinal));
    }

    [Fact]
    public void Only_the_scope_resolver_creates_a_permitted_scope()
    {
        var creators = KnowledgeSources()
            .Where(f => ScopeCreation().IsMatch(File.ReadAllText(f)))
            .Select(Path.GetFileName)
            .ToArray();

        creators.Should().Equal(["ScopeResolver.cs"], "BR-SEARCH-ONLY-WITHIN-SCOPE: the resolver is the only creator");
    }

    [Fact]
    public void No_assembly_other_than_Knowledge_creates_or_subclasses_a_permitted_scope()
    {
        var others = RepositoryPaths.SourceFiles(RepositoryPaths.Backend)
            .Where(f => !f.StartsWith(KnowledgeDir, StringComparison.Ordinal))
            .Where(f => File.ReadAllText(f).Contains("PermittedScope", StringComparison.Ordinal))
            .ToArray();

        others.Should().BeEmpty("no other production code names the scope type, so none can forge it");
    }

    [Fact]
    public void The_scope_constructor_is_internal_and_the_type_is_sealed()
    {
        var text = File.ReadAllText(KnowledgeSources().Single(f => f.EndsWith("PermittedScope.cs", StringComparison.Ordinal)));

        text.Should().Contain("public sealed class PermittedScope").And.Contain("internal PermittedScope(");
        text.Should().NotContain("public PermittedScope(").And.NotContain("protected PermittedScope(");
    }

    [Fact]
    public void Search_accepts_only_a_scope_not_a_caller_or_a_list_of_sources()
    {
        var search = File.ReadAllText(KnowledgeSources().Single(f => f.EndsWith("KnowledgeSearch.cs", StringComparison.Ordinal)));

        search.Should().Contain("SearchAsync(PermittedScope scope");
    }
}
