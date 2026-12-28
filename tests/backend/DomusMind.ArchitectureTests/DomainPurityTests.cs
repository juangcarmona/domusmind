using DomusMind.Domain.Abstractions;

namespace DomusMind.ArchitectureTests;

public sealed class DomainPurityTests
{
    private static readonly string[] ForbiddenPrefixes =
    [
        "Microsoft.EntityFrameworkCore",
        "Microsoft.AspNetCore",
        "Microsoft.Extensions.DependencyInjection",
        "Microsoft.Extensions.Logging",
        "Npgsql",
        "System.Data",
        "DomusMind.Application",
        "DomusMind.Infrastructure",
        "DomusMind.Api",
        "DomusMind.Contracts",
    ];

    [Fact]
    public void Domain_references_no_framework_or_infrastructure_assembly()
    {
        var references = typeof(Entity<>).Assembly.GetReferencedAssemblies()
            .Select(a => a.Name!)
            .Where(n => ForbiddenPrefixes.Any(p => n.StartsWith(p, StringComparison.Ordinal)))
            .ToArray();

        references.Should().BeEmpty("the domain is framework-agnostic (ADR-0004, ADR-0024)");
    }

    [Fact]
    public void Domain_project_references_no_package()
    {
        var csproj = File.ReadAllText(Path.Combine(RepositoryPaths.Backend, "DomusMind.Domain", "DomusMind.Domain.csproj"));
        csproj.Should().NotContain("PackageReference");
        csproj.Should().NotContain("ProjectReference");
    }
}
