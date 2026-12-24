using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace DomusMind.Modules.Languages.Persistence;

/// <summary>Design-time factory used by `dotnet ef migrations`; it never runs in the application.</summary>
internal sealed class LanguagesDbContextFactory : IDesignTimeDbContextFactory<LanguagesDbContext>
{
    public LanguagesDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString =
            configuration.GetConnectionString("domusmind")
            ?? configuration["ConnectionStrings:domusmind"]
            ?? throw new InvalidOperationException(
                "Connection string 'domusmind' was not found for design-time DbContext creation.");

        return new LanguagesDbContext(LanguagesPersistence.Options(connectionString));
    }
}
