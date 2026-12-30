using System.Xml.Linq;

namespace DomusMind.ArchitectureTests;

/// <summary>ADR-0019: the node program is a separate, outbound-only program that knows no core assembly.</summary>
public sealed class NodeProgramTests
{
    private static readonly string[] NodeAssemblies = ["DomusMind.Node", "DomusMind.Node.Protocol", "DomusMind.Node.Execution", "DomusMind.Node.Executor"];

    private static readonly string[] CoreNamespaces =
    [
        "DomusMind.Application", "DomusMind.Domain", "DomusMind.Infrastructure",
        "DomusMind.Contracts", "DomusMind.Api", "DomusMind.Modules"
    ];

    private static string Dir(string assembly) => Path.Combine(RepositoryPaths.Backend, assembly);

    [Fact]
    public void Node_runtime_assemblies_exist_and_are_in_the_solution()
    {
        var solution = File.ReadAllText(Path.Combine(RepositoryPaths.Root, "DomusMind.slnx"));

        NodeAssemblies.Should().HaveCount(4);
        foreach (var assembly in NodeAssemblies)
        {
            File.Exists(Path.Combine(Dir(assembly), assembly + ".csproj")).Should().BeTrue(assembly);
            solution.Should().Contain($"{assembly}/{assembly}.csproj");
        }
    }

    [Fact]
    public void The_node_assemblies_reference_no_core_assembly()
    {
        var references = NodeAssemblies
            .SelectMany(a => XDocument.Load(Path.Combine(Dir(a), a + ".csproj")).Descendants()
                .Where(e => e.Name.LocalName == "ProjectReference")
                .Select(e => Path.GetFileNameWithoutExtension(((string?)e.Attribute("Include") ?? string.Empty).Replace('\\', '/'))))
            .ToArray();

        references.Should().NotBeEmpty("the node references its Protocol assembly, so the scan has a target");
        references.Should().OnlyContain(r => NodeAssemblies.Contains(r), "the node knows no core assembly");
    }

    [Fact]
    public void The_node_sources_use_no_core_namespace_and_no_ASP_NET_server()
    {
        var files = NodeAssemblies.SelectMany(a => RepositoryPaths.SourceFiles(Dir(a))).ToArray();
        files.Should().NotBeEmpty("a scan with no files would pass vacuously");

        var offenders = files
            .SelectMany(f => File.ReadAllLines(f).Select(line => (f, line)))
            .Where(x => x.line.TrimStart().StartsWith("using ", StringComparison.Ordinal)
                && (CoreNamespaces.Any(n => x.line.Contains(n, StringComparison.Ordinal))
                    || x.line.Contains("Microsoft.AspNetCore", StringComparison.Ordinal)))
            .Select(x => x.f + ": " + x.line.Trim())
            .ToArray();

        offenders.Should().BeEmpty();
    }

    [Fact]
    public void The_node_program_is_published_as_native_AOT_and_is_AOT_compatible()
    {
        var node = XDocument.Load(Path.Combine(Dir("DomusMind.Node"), "DomusMind.Node.csproj"));
        string? Prop(string name) => node.Descendants().FirstOrDefault(e => e.Name.LocalName == name)?.Value;

        Prop("PublishAot").Should().Be("true");
        Prop("IsAotCompatible").Should().Be("true");
    }
}
