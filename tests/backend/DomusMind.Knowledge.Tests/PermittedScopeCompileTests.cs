using DomusMind.Modules.Knowledge.Search;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace DomusMind.Knowledge.Tests;

/// <summary>The compile-fail fixture for BR-SEARCH-ONLY-WITHIN-SCOPE: code outside the Knowledge assembly cannot create a permitted scope.</summary>
public sealed class PermittedScopeCompileTests
{
    private static string[] Errors(string source)
    {
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(p => MetadataReference.CreateFromFile(p))
            .Append(MetadataReference.CreateFromFile(typeof(PermittedScope).Assembly.Location))
            .Append(MetadataReference.CreateFromFile(typeof(DomusMind.Modules.Knowledge.Contracts.PermittedVersion).Assembly.Location));

        // The fixture assembly is named like another module, not like the Knowledge tests, so it gets no internal access.
        var compilation = CSharpCompilation.Create(
            "DomusMind.Modules.Documents",
            [CSharpSyntaxTree.ParseText(source)],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        return compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.Id).ToArray();
    }

    [Fact]
    public void Another_assembly_can_name_and_pass_a_scope_but_not_construct_one()
    {
        var control = Errors("""
            using DomusMind.Modules.Knowledge.Search;
            public static class Control { public static int Count(PermittedScope scope) => scope.Versions.Count; }
            """);
        control.Should().BeEmpty("the control must compile, or the next assertion proves nothing");

        var forged = Errors("""
            using System.Collections.Generic;
            using DomusMind.Modules.Knowledge.Contracts;
            using DomusMind.Modules.Knowledge.Search;
            public static class Forge
            {
                public static PermittedScope Make() => new PermittedScope(new List<PermittedVersion> { new("documents", "salary-slip", "v1") });
            }
            """);
        forged.Should().Contain(id => id == "CS0122" || id == "CS1729", "the only constructor is internal to the Knowledge assembly");
    }

    [Fact]
    public void The_resolver_cannot_be_used_from_outside_either()
    {
        Errors("""
            using DomusMind.Modules.Knowledge.Search;
            public static class Use { public static object Make() => new ScopeResolver(null!, null!); }
            """).Should().Contain("CS0122");
    }
}
