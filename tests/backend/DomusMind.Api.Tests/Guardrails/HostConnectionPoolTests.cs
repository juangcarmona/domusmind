using System.Diagnostics;
using DomusMind.Api.Tests.Languages;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DomusMind.Api.Tests.Guardrails;

[Collection(ComposedAppCollection.Name)]
public sealed class HostConnectionPoolTests(ComposedApp app)
{
    [Fact]
    public async Task Disposing_a_host_closes_its_idle_connections_and_preserves_another_pool()
    {
        var admin = await PostgreSqlServer.AdminConnectionStringAsync();
        var unrelated = new NpgsqlConnectionStringBuilder(admin) { ApplicationName = Guid.NewGuid().ToString() }.ConnectionString;
        try
        {
            var otherPid = await BorrowAsync(unrelated);
            int ownedPid;
            string connection;
            await using (var host = await app.StartProductionAsync())
            {
                connection = host.Services.GetRequiredService<IConfiguration>().GetConnectionString("domusmind")!;
                Assert.Equal(5, new NpgsqlConnectionStringBuilder(connection).MaxPoolSize);
                ownedPid = await BorrowAsync(connection);
            }
            Assert.Equal(otherPid, await BorrowAsync(unrelated));
            try { Assert.NotEqual(ownedPid, await BorrowAsync(connection)); }
            finally { PostgreSqlServer.ClearPool(connection); }
            await using var control = new NpgsqlConnection(admin);
            await control.OpenAsync();
            await using var command = new NpgsqlCommand("SELECT count(*) FROM pg_stat_activity WHERE pid = @pid", control);
            command.Parameters.AddWithValue("pid", ownedPid);
            // ClearPool retires the connector immediately. PostgreSQL removes its
            // backend from pg_stat_activity after processing the termination packet.
            var elapsed = Stopwatch.StartNew();
            var remaining = (long)(await command.ExecuteScalarAsync())!;
            while (remaining != 0 && elapsed.Elapsed < TimeSpan.FromSeconds(2))
            {
                await Task.Delay(10);
                remaining = (long)(await command.ExecuteScalarAsync())!;
            }
            Assert.Equal(0L, remaining);
        }
        finally { PostgreSqlServer.ClearPool(unrelated); }
    }

    private static async Task<int> BorrowAsync(string connectionString)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        return connection.ProcessID;
    }
}
