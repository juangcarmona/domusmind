using DomusMind.Api.Tests.Languages;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;

namespace DomusMind.Api.Tests.Operation;

/// <summary>At-most-once across processes: two services with their own connections race on one confirmation in real PostgreSQL.</summary>
public sealed class HomeActionPostgreSqlTests
{
    [Fact]
    public async Task Many_services_confirming_one_offer_at_once_send_exactly_one_action()
    {
        var admin = await PostgreSqlServer.AdminConnectionStringAsync();
        var name = $"operation_home_{Guid.NewGuid():N}";
        await ExecuteAsync(admin, $"CREATE DATABASE \"{name}\"");
        var connectionString = new NpgsqlConnectionStringBuilder(admin) { Database = name }.ConnectionString;
        try
        {
            await using (var setup = new OperationDbContext(OperationPersistence.Options(connectionString)))
            {
                await setup.Database.MigrateAsync();
                setup.HomeAssistantConnections.Add(HomeSeed.Ready());
                await setup.SaveChangesAsync();
            }

            var time = new FakeTime(new DateTimeOffset(2027, 1, 15, 9, 0, 0, TimeSpan.Zero));
            var home = HomeSeed.Simulated(time);
            home.BeforeSend = () => Thread.Sleep(150);
            HomeActions Service() => new(() => new OperationDbContext(OperationPersistence.Options(connectionString)), home, home, new FakeMembers(), time,
                Options.Create(new HomeActionOptions { ReportAttempts = 1, ReportInterval = TimeSpan.Zero }), new TestHouseholdProposalAdmission());
            var asker = new HomeAsker(FakeMembers.FamilyId, FakeMembers.ChildUser, HomeChannel.WebChats);
            var offer = (await Service().OfferAsync(asker, new("Living room", "light", HomeActionVerb.TurnOff), CancellationToken.None)).Offer!;

            var answers = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => Task.Run(() => Service().ConfirmAsync(asker, offer.Code, CancellationToken.None))));

            answers.Count(a => a.Status == HomeConfirmStatus.Done).Should().Be(1);
            answers.Count(a => a.Status == HomeConfirmStatus.AlreadyUsed).Should().Be(5);
            home.Sent.Should().HaveCount(1);
        }
        finally
        {
            PostgreSqlServer.ClearPool(connectionString);
            await ExecuteAsync(admin, $"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)");
        }
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }
}
