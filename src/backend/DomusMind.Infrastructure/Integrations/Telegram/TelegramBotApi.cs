using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed partial class TelegramBotApi(HttpClient client, IOptionsMonitor<TelegramOptions> options,
    IHostEnvironment? environment = null) : ITelegramBotApi, ITelegramUpdates, ITelegramMessages
{
    // Development safety: a development start never reaches Telegram, even with Telegram:Enabled, unless
    // Telegram:AllowDevelopmentReceiver is set on purpose. Every Telegram worker gates on this property.
    public bool Enabled => options.CurrentValue.Enabled
        && (environment?.IsDevelopment() != true || options.CurrentValue.AllowDevelopmentReceiver);

    public async Task<TelegramBotIdentity> GetMeAsync(CancellationToken ct)
    {
        var data = await CallAsync("getMe", new { }, ct);
        return Parse(() =>
        {
            var id = data.GetProperty("id").GetInt64();
            var username = data.GetProperty("username").GetString();
            if (id <= 0 || !data.GetProperty("is_bot").GetBoolean()
                || string.IsNullOrEmpty(username) || !UsernamePattern().IsMatch(username))
                throw new TelegramTransportUnavailableException();
            return new TelegramBotIdentity(id, username, Flag(data, "has_topics_enabled"));
        });
    }

    public async Task<TelegramChatIdentity> GetChatAsync(long chatId, CancellationToken ct)
    {
        var data = await CallAsync("getChat", new { chat_id = TelegramNumber(chatId) }, ct);
        return Parse(() => new TelegramChatIdentity(data.GetProperty("id").GetInt64(), data.GetProperty("type").GetString() ?? "",
            data.TryGetProperty("title", out var title) ? title.GetString() ?? "" : "",
            HasText(data, "username") || HasActiveUsernames(data),
            Flag(data, "is_forum"), data.TryGetProperty("linked_chat_id", out _),
            data.TryGetProperty("location", out _)));
    }

    public async Task<int> GetMemberCountAsync(long chatId, CancellationToken ct)
    {
        var result = await CallAsync("getChatMemberCount", new { chat_id = TelegramNumber(chatId) }, ct);
        return Parse(() =>
        {
            var count = result.GetInt32();
            return count >= 0 ? count : throw new TelegramTransportUnavailableException();
        });
    }

    public async Task<TelegramChatMember> GetMemberAsync(long chatId, long userId, CancellationToken ct)
    {
        var result = await CallAsync("getChatMember", new
            { chat_id = TelegramNumber(chatId), user_id = userId }, ct);
        return Parse(() =>
        {
            var user = result.GetProperty("user");
            return new TelegramChatMember(user.GetProperty("id").GetInt64(), user.GetProperty("is_bot").GetBoolean(),
                result.GetProperty("status").GetString() ?? "",
                result.TryGetProperty("is_member", out var present) ? present.GetBoolean() : null);
        });
    }

    private async Task<JsonElement> CallAsync(string method, object body, CancellationToken ct, string? scopedToken = null)
    {
        try
        {
            using var request = await CreateRequestAsync(method, body, ct, scopedToken);
            using var response = await client.SendAsync(request, ct);
            if (response.StatusCode == System.Net.HttpStatusCode.Conflict) throw new TelegramConsumerConflictException();
            if (!response.IsSuccessStatusCode) throw new TelegramTransportUnavailableException();
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            if (!json.RootElement.GetProperty("ok").GetBoolean()) throw new TelegramTransportUnavailableException();
            return json.RootElement.GetProperty("result").Clone();
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException
            or IOException or UnauthorizedAccessException or JsonException or KeyNotFoundException
            or InvalidOperationException or FormatException or ArgumentException)
        {
            // Deliberately omit the original exception: its URI may contain the bot token.
            throw new TelegramTransportUnavailableException();
        }
    }

    private async Task<HttpRequestMessage> CreateRequestAsync(string method, object body, CancellationToken ct,
        string? scopedToken = null)
    {
        var token = scopedToken ?? await ReadConfiguredTokenAsync(ct);
        return new HttpRequestMessage(HttpMethod.Post,
                new Uri($"https://api.telegram.org/bot{token}/{method}")) { Content = JsonContent.Create(body) };
    }

    private async Task<string> ReadConfiguredTokenAsync(CancellationToken ct)
    {
        var settings = options.CurrentValue;
        if (!Enabled || string.IsNullOrWhiteSpace(settings.BotTokenFile))
            throw new TelegramTransportUnavailableException();
        var file = new FileInfo(settings.BotTokenFile);
        if (!file.Exists || file.Length is < 20 or > 512) throw new TelegramTransportUnavailableException();
        var token = (await File.ReadAllTextAsync(settings.BotTokenFile, ct)).Trim();
        if (!TokenPattern().IsMatch(token)) throw new TelegramTransportUnavailableException();
        return token;
    }

    private static string TelegramNumber(long value) => value.ToString(System.Globalization.CultureInfo.InvariantCulture);
    private static T Parse<T>(Func<T> parse)
    {
        try { return parse(); }
        catch (Exception error) when (error is JsonException or KeyNotFoundException
            or InvalidOperationException or FormatException)
        { throw new TelegramTransportUnavailableException(); }
    }
    private static bool Flag(JsonElement data, string key) => data.TryGetProperty(key, out var value)
        && value.GetBoolean();
    private static bool HasText(JsonElement data, string key) => data.TryGetProperty(key, out var value)
        && !string.IsNullOrEmpty(value.GetString());
    private static bool HasActiveUsernames(JsonElement data)
    {
        if (!data.TryGetProperty("active_usernames", out var names)) return false;
        if (names.ValueKind != JsonValueKind.Array) throw new TelegramTransportUnavailableException();
        return names.GetArrayLength() > 0;
    }
    [GeneratedRegex("^[0-9]+:[A-Za-z0-9_-]{20,128}$")]
    private static partial Regex TokenPattern();
    [GeneratedRegex("^[A-Za-z0-9_]{5,32}$")]
    private static partial Regex UsernamePattern();
}
