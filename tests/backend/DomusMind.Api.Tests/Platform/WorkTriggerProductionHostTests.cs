using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Infrastructure.Auth;
using DomusMind.Modules.Platform.Contracts;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;

namespace DomusMind.Api.Tests.Platform;

/// <summary>
/// The real Program.cs against PostgreSQL (issue #452): the trigger routes are mapped behind the operator policy, the scheduler runs
/// as a hosted service and the household Agenda is registered as a source. Nothing in it is replaced.
/// </summary>
public sealed class WorkTriggerProductionHostTests
{
    private static readonly Guid ConfiguredOperator = Guid.Parse("afa5d399-6d10-44a5-b79c-215628a011d9");
    private const string Email = "owner@example.test";
    private const string Password = "Synthetic-Passw0rd!";

    private static async Task<string> CreateDatabaseAsync(string admin, string purpose)
    {
        var name = $"{purpose}_triggers_{Guid.NewGuid():N}";
        await using var connection = new NpgsqlConnection(admin);
        await connection.OpenAsync();
        await using var create = new NpgsqlCommand($"CREATE DATABASE \"{name}\"", connection);
        await create.ExecuteNonQueryAsync();
        return new NpgsqlConnectionStringBuilder(admin) { Database = name }.ConnectionString;
    }

    [Fact]
    public async Task The_production_host_maps_the_trigger_routes_runs_the_scheduler_and_knows_the_agenda_source()
    {
        var admin = await DomusMind.Api.Tests.Languages.PostgreSqlServer.AdminConnectionStringAsync();
        var core = await CreateDatabaseAsync(admin, "core");
        var ledger = await CreateDatabaseAsync(admin, "ledger");
        await using var host = new WebApplicationFactory<DomusMind.Api.Auth.ProductionOriginBoundary>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:domusmind", core);
            builder.UseSetting("ConnectionStrings:removals", ledger);
            builder.UseSetting("BootstrapAdmin:Enabled", "true");
            builder.UseSetting("Platform:Operators:UserIds:0", ConfiguredOperator.ToString());
            builder.UseSetting("BootstrapAdmin:Email", Email);
            builder.UseSetting("BootstrapAdmin:Password", Password);
            builder.UseSetting("BootstrapAdmin:DisplayName", "Synthetic Owner");
            builder.UseSetting("Jwt:SigningKey", "dev-only-signing-key-for-the-end-to-end-test-0001");
        });
        using var client = host.CreateClient();

        var anonymous = await client.PostAsJsonAsync("/api/platform/triggers/preview", new { atLocal = "09:00", timeZoneId = "Europe/Madrid" });
        var login = await client.PostAsJsonAsync("/api/auth/login", new { email = Email, password = Password });
        login.StatusCode.Should().Be(HttpStatusCode.OK, await login.Content.ReadAsStringAsync());
        var member = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", member);
        var withoutRole = await client.PostAsJsonAsync("/api/platform/triggers/preview", new { atLocal = "09:00", timeZoneId = "Europe/Madrid" });

        var userId = Guid.Parse(new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().ReadJwtToken(member).Subject);
        using var tokenScope = host.Services.CreateScope();
        var operatorToken = tokenScope.ServiceProvider.GetRequiredService<DomusMind.Application.Abstractions.Security.IAccessTokenGenerator>().Generate(userId, Email, ["operator"]);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", operatorToken);
        var preview = await client.PostAsJsonAsync("/api/platform/triggers/preview", new { atLocal = "09:00", timeZoneId = "Europe/Madrid", count = 2 });

        var configuredToken = tokenScope.ServiceProvider
            .GetRequiredService<DomusMind.Application.Abstractions.Security.IAccessTokenGenerator>()
            .Generate(ConfiguredOperator, Email, []);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", configuredToken);
        var configuredPreview = await client.PostAsJsonAsync("/api/platform/triggers/preview",
            new { atLocal = "09:00", timeZoneId = "Europe/Madrid", count = 2 });

        configuredPreview.StatusCode.Should().Be(HttpStatusCode.OK);
        anonymous.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        withoutRole.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        preview.StatusCode.Should().Be(HttpStatusCode.OK);
        host.Services.GetServices<IHostedService>().Select(s => s.GetType().Name).Should().Contain("TriggerScheduler");
        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetServices<IJobSource>().Select(s => s.Module).Should().Contain("agenda");
    }
}
