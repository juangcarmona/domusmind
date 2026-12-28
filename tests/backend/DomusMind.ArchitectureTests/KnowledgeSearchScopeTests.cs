using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace DomusMind.ArchitectureTests;

/// <summary>BR-SEARCH-ONLY-WITHIN-SCOPE (ADR-0021 decision 4): only the scope resolver creates a permitted scope.</summary>
public sealed class KnowledgeSearchScopeTests
{
    private static readonly string KnowledgeDir = Path.Combine(RepositoryPaths.Backend, "DomusMind.Modules.Knowledge");

    private static string[] KnowledgeSources() => RepositoryPaths.SourceFiles(KnowledgeDir).ToArray();

    /// <summary>
    /// Parsed syntax, not text: an explicit <c>new PermittedScope(...)</c>, or any target-typed <c>new(...)</c> in a file that names the
    /// scope type. The second rule is conservative (it may flag a file that only uses <c>new()</c> for something else), which is the safe direction.
    /// </summary>
    private static bool CreatesScope(string file)
    {
        var text = File.ReadAllText(file);
        if (!text.Contains("PermittedScope", StringComparison.Ordinal)) return false;
        var root = CSharpSyntaxTree.ParseText(text).GetRoot();
        var explicitNew = root.DescendantNodes().OfType<ObjectCreationExpressionSyntax>()
            .Any(n => n.Type.ToString().EndsWith("PermittedScope", StringComparison.Ordinal));
        return explicitNew || root.DescendantNodes().OfType<ImplicitObjectCreationExpressionSyntax>().Any();
    }

    [Fact]
    public void The_scan_sees_the_module_and_the_scope_type()
    {
        KnowledgeSources().Length.Should().BeGreaterThan(10, "a scan over zero files would pass vacuously");
        KnowledgeSources().Should().Contain(f => Path.GetFileName(f) == "PermittedScope.cs");
        KnowledgeSources().Should().Contain(f => f.EndsWith("ScopeResolver.cs", StringComparison.Ordinal));
    }

    [Fact]
    public void Only_the_scope_resolver_creates_a_permitted_scope()
    {
        var creators = KnowledgeSources()
            .Where(CreatesScope)
            .Select(Path.GetFileName)
            .ToArray();

        creators.Should().Equal(["ScopeResolver.cs"], "BR-SEARCH-ONLY-WITHIN-SCOPE: the resolver is the only creator");
    }

    [Theory]
    [InlineData("class A { object M() { return new PermittedScope([]); } }", true)]
    [InlineData("class A { object M() { PermittedScope s = new([]); return s; } } // PermittedScope", true)]
    [InlineData("class A { object M() { return new Other(); } } // PermittedScope", false)]
    public void The_creation_check_finds_explicit_and_target_typed_creation(string code, bool expected)
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.cs");
        File.WriteAllText(path, code);
        try { CreatesScope(path).Should().Be(expected); }
        finally { File.Delete(path); }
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
    public void The_scope_type_and_its_constructor_are_internal_and_the_type_is_sealed()
    {
        var text = File.ReadAllText(KnowledgeSources().Single(f => Path.GetFileName(f) == "PermittedScope.cs"));

        text.Should().Contain("internal sealed class PermittedScope").And.Contain("internal PermittedScope(");
        text.Should().NotContain("public PermittedScope(").And.NotContain("protected PermittedScope(");
    }

    [Fact]
    public void Search_accepts_only_a_scope_not_a_caller_or_a_list_of_sources()
    {
        var search = File.ReadAllText(KnowledgeSources().Single(f => Path.GetFileName(f) == "KnowledgeSearch.cs"));

        search.Should().Contain("SearchAsync(PermittedScope scope");
    }
}
