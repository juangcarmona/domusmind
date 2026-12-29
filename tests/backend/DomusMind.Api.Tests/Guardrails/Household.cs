using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.Family;
using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Domain.Family;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Persistence;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Modules.Platform.Requests;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Guardrails;

internal sealed record Person(Guid UserId, Guid MemberId, HttpClient Client);

internal sealed record ImportedEntry(Guid ConnectionId, Guid FeedId, Guid EntryId, string Title, string AccountEmail);

/// <summary>A household created through the API: two adults, one of them the manager, and a child, each with their own session.</summary>
internal sealed class Household
{
    public static readonly DateOnly Day = new(2027, 3, 10);

    private readonly ComposedApp _app;

    private Household(ComposedApp app) => _app = app;

    public Guid Id { get; private set; }
    public Person Manager { get; private set; } = null!;
    public Person Adult { get; private set; } = null!;
    public Person Child { get; private set; } = null!;

    public static async Task<Household> CreateAsync(ComposedApp app)
    {
        var household = new Household(app);
        var managerUser = Guid.NewGuid();
        var client = household.SignIn(managerUser);
        household.Id = (await PostAsync(client, "/api/families", new CreateFamilyRequest("Synthetic household", "en"))).GetProperty("familyId").GetGuid();
        await PostAsync(client, $"/api/families/{household.Id}/onboarding", new CompleteOnboardingRequest("Juan Padre", null, null));
        var members = await client.GetFromJsonAsync<JsonElement>($"/api/families/{household.Id}/members");
        household.Manager = new Person(managerUser, members.EnumerateArray().Single().GetProperty("memberId").GetGuid(), client);
        using (var scope = app.Services.CreateScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<IAuthUserRepository>();
            await users.AddAsync(new AuthUserRecord(managerUser, $"{managerUser:N}@example.test",
                "synthetic-password-hash", MemberId: household.Manager.MemberId), default);
            await users.SaveChangesAsync(default);
        }

        household.Adult = await household.AddAsync("Marta", "Adult");
        household.Child = await household.AddAsync("Juanito", "Child");
        return household;
    }

    private async Task<Person> AddAsync(string name, string role)
    {
        var member = (await PostAsync(Manager.Client, $"/api/families/{Id}/members", new AddMemberRequest(name, role))).GetProperty("memberId").GetGuid();
        var access = await PostAsync(Manager.Client, $"/api/families/{Id}/members/{member}/provision-access",
            new ProvisionMemberAccessRequest($"{Guid.NewGuid():N}@example.test", name));
        var user = access.GetProperty("userId").GetGuid();
        return new Person(user, member, SignIn(user));
    }

    /// <summary>How the API writes enumerations.</summary>
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } };

    private HttpClient SignIn(Guid user) => SignIn(_app, user);

    /// <summary>A session of an account that may not belong to any household yet.</summary>
    public static HttpClient SignIn(ComposedApp app, Guid user)
    {
        using var scope = app.Services.CreateScope();
        var token = scope.ServiceProvider.GetRequiredService<IAccessTokenGenerator>().Generate(user, $"{user:N}@example.test");
        var client = app.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public async Task<Guid> PlanAsync(Person author, params Guid[] participants)
    {
        var plan = await PostAsync(author.Client, "/api/events", PlanFor(participants));
        return plan.GetProperty("calendarEventId").GetGuid();
    }

    public ScheduleEventRequest PlanFor(params Guid[] participants) =>
        new("Dentist", Id, Day.ToString("yyyy-MM-dd"), "17:00", null, null, null, null, participants, null);

    /// <summary>An imported entry with a title no other test data holds, so that finding it in a response proves a disclosure.</summary>
    public async Task<ImportedEntry> ImportAsync(Person owner, string sensitivity = "normal")
    {
        using var scope = _app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CalendarDbContext>();
        var now = DateTime.UtcNow;
        var email = $"{Guid.NewGuid():N}@outlook.example.test";
        var connection = ExternalCalendarConnection.Connect(ExternalCalendarConnectionId.New(), FamilyId.From(Id), MemberId.From(owner.MemberId),
            ExternalCalendarProvider.Microsoft, Guid.NewGuid().ToString("N"), email, null, null, now);
        connection.AddOrUpdateFeed("synthetic-calendar", "Synthetic calendar", isDefault: true, isSelected: true, now);
        connection.ClearDomainEvents();
        var entry = new ExternalCalendarEntry
        {
            Id = Guid.NewGuid(), ConnectionId = connection.Id.Value, FeedId = connection.Feeds.Single().Id, Provider = "microsoft",
            ExternalEventId = Guid.NewGuid().ToString("N"), ProviderSensitivity = sensitivity, Title = $"private-{Guid.NewGuid():N}", Status = "confirmed",
            StartsAtUtc = Day.ToDateTime(new TimeOnly(9, 0), DateTimeKind.Utc), EndsAtUtc = Day.ToDateTime(new TimeOnly(10, 0), DateTimeKind.Utc),
            LastSeenAtUtc = now, CreatedAtUtc = now, UpdatedAtUtc = now,
        };
        db.Add(connection);
        db.Add(entry);
        await db.SaveChangesAsync();
        return new ImportedEntry(connection.Id.Value, entry.FeedId, entry.Id, entry.Title, email);
    }

    public async Task<Guid> AppliedHomeClassificationAsync()
    {
        using var scope = _app.Services.CreateScope();
        var platform = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var operation = scope.ServiceProvider.GetRequiredService<OperationDbContext>();
        var id = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        platform.WorkItems.Add(new WorkItem
        {
            Id = new WorkItemId(id), RootId = id, Requester = Manager.UserId,
            Kind = AgentRequestPayload.Kind, Agent = AgentCatalogue.Gecko,
            Payload = AgentRequestPayload.Create("Review devices", Manager.UserId, Id,
                conversationId: Guid.NewGuid(), homeSetupManager: true),
            Status = WorkStatus.Completed, MaxAttempts = 1, DeadlineAt = now.AddMinutes(10),
            CreatedAt = now, UpdatedAt = now, CompletedAt = now, IdempotencyKey = id.ToString(),
        });
        await platform.SaveChangesAsync();
        var proposal = new HomeClassificationProposal(id, Id, Manager.UserId,
            """{"requestedHomes":[],"groups":[]}""", now.AddMinutes(10));
        proposal.Apply(now);
        operation.HomeClassificationProposals.Add(proposal);
        await operation.SaveChangesAsync();
        (await scope.ServiceProvider.GetRequiredService<IUserFamilyAccessReader>().GetFamilyIdForUserAsync(Manager.UserId))
            .Should().Be(Id, "the requesting manager must have a linked account");
        (await scope.ServiceProvider.GetRequiredService<IHomeMembers>().FindLinkedAsync(Id, Manager.UserId, default))
            .Should().Be(new HomeMember(Manager.MemberId, IsAdult: true, IsManager: true));
        (await scope.ServiceProvider.GetRequiredService<IHomeClassificationWork>().IsReviewableAsync(id, Id, Manager.UserId, default))
            .Should().BeTrue("the classification fixture must admit the original work item");
        return id;
    }

    private static async Task<JsonElement> PostAsync(HttpClient client, string path, object body)
    {
        using var response = await client.PostAsJsonAsync(path, body);
        var text = await response.Content.ReadAsStringAsync();
        response.IsSuccessStatusCode.Should().BeTrue($"the test household needs POST {path}, which answered {(int)response.StatusCode}: {text}");
        return text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone();
    }
}
