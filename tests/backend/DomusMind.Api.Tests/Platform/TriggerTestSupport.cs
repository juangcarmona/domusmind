using System.Net.Http.Json;
using System.Text.Json;
using Npgsql;

namespace DomusMind.Api.Tests.Platform;

/// <summary>Calls the trigger routes as the operator and reads the stored rows, so tests state outcomes, not implementation.</summary>
internal static class TriggerTestSupport
{
    public const string Job = "source-change-summary";
    public const string Zone = "Europe/Madrid";

    public static object NewTrigger(string at = "09:00", string zone = Zone, string job = Job, string? recordId = null) =>
        new { job, sourceModule = "agenda", sourceRecordId = recordId ?? AgentApiHost.Household.ToString(), atLocal = at, timeZoneId = zone };

    public static async Task<JsonElement> SendAsync(this AgentApiHost host, HttpMethod method, string uri, Guid user, object? body = null)
    {
        var response = await host.Client.SendAsync(host.AsOperator(method, uri, user, body));
        var text = await response.Content.ReadAsStringAsync();
        return text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone();
    }

    public static async Task<HttpResponseMessage> PostAsync(this AgentApiHost host, string uri, Guid user, object? body = null) =>
        await host.Client.SendAsync(host.AsOperator(HttpMethod.Post, uri, user, body));

    public static async Task<Guid> CreateAsync(this AgentApiHost host, Guid user, object? body = null)
    {
        var response = await host.Client.SendAsync(host.AsOperator(HttpMethod.Post, "/api/platform/triggers", user, body ?? NewTrigger()));
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("id").GetGuid();
    }

    public static async Task<JsonElement> GetTriggerAsync(this AgentApiHost host, Guid user, Guid id)
    {
        var list = await host.SendAsync(HttpMethod.Get, "/api/platform/triggers", user);
        return list.EnumerateArray().Single(t => t.GetProperty("id").GetGuid() == id);
    }

    public static async Task<long> CountAsync(AgentApiDatabase database, string sql)
    {
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return (long)(await command.ExecuteScalarAsync())!;
    }
}
