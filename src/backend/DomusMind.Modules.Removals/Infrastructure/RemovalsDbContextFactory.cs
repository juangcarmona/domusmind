using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace DomusMind.Modules.Removals.Infrastructure;

/// <summary>Design-time factory used by `dotnet ef migrations`; it never runs in the application.</summary>
internal sealed class RemovalsDbContextFactory : IDesignTimeDbContextFactory<RemovalsDbContext>
{
    public RemovalsDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString =
            configuration.GetConnectionString("removals")
            ?? configuration["ConnectionStrings:removals"]
            ?? throw new InvalidOperationException(
                "Connection string 'removals' was not found for design-time DbContext creation.");

        return new RemovalsDbContext(RemovalsPersistence.Options(connectionString));
    }
}
