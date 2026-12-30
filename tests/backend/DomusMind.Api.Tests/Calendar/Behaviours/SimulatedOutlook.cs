using System.Collections.Concurrent;
using System.Net;
using System.Runtime.CompilerServices;
using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Modules.Calendar.Integrations;
using DomusMind.Modules.Calendar.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Api.Tests.Calendar.Behaviours;

/// <summary>A Microsoft account that a test controls. Its key stands for the authorization code that the person gets.</summary>
internal sealed class OutlookAccount
{
    private static readonly ConcurrentDictionary<string, OutlookAccount> All = new();

    public string Key { get; } = Guid.NewGuid().ToString("N");
    public string Email => $"{Key}@outlook.example.test";
    public Dictionary<string, List<ExternalCalendarProviderEvent>> Calendars { get; } = [];
    public HashSet<string> Failing { get; } = [];
    public bool Expired { get; set; }
    public bool CursorIsGone { get; set; }
    public List<string> Requests { get; } = [];
    /// <summary>Microsoft reports changes only inside the dates of the last full load.</summary>
    public Dictionary<string, (DateTime Start, DateTime End)> Loaded { get; } = [];
    public Func<Task>? DuringLoad { get; set; }

    public OutlookAccount(params string[] calendars)
    {
        foreach (var calendar in calendars) Calendars[calendar] = [];
        All[Key] = this;
    }

    public static OutlookAccount Of(string key) => All[key];

    public ExternalCalendarProviderEvent Add(string calendar, string title, DateTime start, string sensitivity = "normal")
    {
        var entry = new ExternalCalendarProviderEvent(Guid.NewGuid().ToString("N"), null, null, title, start, start.AddHours(1), false, "Room 1", null,
            "confirmed", "https://outlook.example.test/item", start, false, "UTC", sensitivity);
        Calendars[calendar].Add(entry);
        return entry;
    }
}

/// <summary>Takes the place of Microsoft in the composed application, so that no test calls it.</summary>
internal sealed class SimulatedOutlook(CalendarDbContext db) : IExternalCalendarAuthService, IExternalCalendarProviderClient
{
    public Task<string?> CreateAuthorizationUrlAsync(Guid familyId, Guid memberId, Guid requestedByUserId, string redirectUri,
        CancellationToken cancellationToken = default) => Task.FromResult<string?>("https://login.example.test/authorize");

    public Task<ExternalCalendarProviderAccount> ExchangeAuthorizationCodeAsync(string authorizationCode, string state, Guid familyId, Guid memberId,
        Guid requestedByUserId, string redirectUri, CancellationToken cancellationToken = default)
    {
        var account = OutlookAccount.Of(authorizationCode);
        return Task.FromResult(new ExternalCalendarProviderAccount(account.Key, account.Email, null, "encrypted", "Calendars.Read offline_access"));
    }

    public async Task<string?> GetAccessTokenAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        var id = ExternalCalendarConnectionId.From(connectionId);
        var key = await db.Set<ExternalCalendarConnection>().AsNoTracking().Where(c => c.Id == id).Select(c => c.ProviderAccountId).SingleAsync(cancellationToken);
        return OutlookAccount.Of(key).Expired ? null : key;
    }

    public Task RevokeAsync(Guid connectionId, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task<IReadOnlyCollection<ExternalCalendarProviderCalendar>> GetCalendarsAsync(string accessToken, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyCollection<ExternalCalendarProviderCalendar>>(
            [.. OutlookAccount.Of(accessToken).Calendars.Keys.Select((name, index) => new ExternalCalendarProviderCalendar(name, name, index == 0))]);

    public IAsyncEnumerable<ExternalCalendarProviderDeltaPage> GetInitialEventsAsync(string accessToken, string calendarId, DateTime windowStartUtc,
        DateTime windowEndUtc, CancellationToken cancellationToken = default)
    {
        OutlookAccount.Of(accessToken).Loaded[calendarId] = (windowStartUtc, windowEndUtc);
        return LoadAsync(accessToken, calendarId, "full", cancellationToken);
    }

    public IAsyncEnumerable<ExternalCalendarProviderDeltaPage> GetDeltaEventsAsync(string accessToken, string calendarId, string deltaToken,
        CancellationToken cancellationToken = default)
    {
        if (OutlookAccount.Of(accessToken).CursorIsGone) throw new HttpRequestException("gone", null, HttpStatusCode.Gone);
        return LoadAsync(accessToken, calendarId, "changes", cancellationToken);
    }

    private static async IAsyncEnumerable<ExternalCalendarProviderDeltaPage> LoadAsync(string key, string calendar, string kind,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var account = OutlookAccount.Of(key);
        account.Requests.Add($"{kind} {calendar}");
        if (account.DuringLoad is { } during) await during();
        cancellationToken.ThrowIfCancellationRequested();
        if (account.Failing.Contains(calendar)) throw new HttpRequestException("the calendar cannot be read");
        var (start, end) = account.Loaded[calendar];
        yield return new([.. account.Calendars[calendar].Where(entry => entry.StartsAtUtc < end && entry.EndsAtUtc > start)], $"cursor-{Guid.NewGuid():N}", true);
    }
}
