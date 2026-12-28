using System.Xml.Linq;

namespace DomusMind.ArchitectureTests;

public sealed class DocumentsModuleTests
{
    [Fact]
    public void The_documents_project_has_no_controller_or_infrastructure_reference()
    {
        var root = Path.Combine(RepositoryPaths.Backend, "DomusMind.Modules.Documents");
        var project = Path.Combine(root, "DomusMind.Modules.Documents.csproj");
        File.Exists(project).Should().BeTrue();
        var references = XDocument.Load(project).Descendants()
            .Where(item => item.Name.LocalName == "ProjectReference")
            .Select(item => (string?)item.Attribute("Include") ?? string.Empty).ToArray();
        references.Should().Contain(path => path.Contains("DomusMind.Modules.Documents.Contracts", StringComparison.Ordinal));
        references.Should().NotContain(path => path.Contains("DomusMind.Infrastructure", StringComparison.Ordinal));
        RepositoryPaths.SourceFiles(root).Select(File.ReadAllText)
            .Should().NotContain(source => source.Contains("ControllerBase", StringComparison.Ordinal)
                || source.Contains("[ApiController]", StringComparison.Ordinal));
    }
}
