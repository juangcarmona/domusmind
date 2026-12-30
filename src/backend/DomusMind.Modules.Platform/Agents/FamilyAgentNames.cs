using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Platform.Agents;

internal sealed class FamilyAgentNames(PlatformDbContext db, TimeProvider clock) : IFamilyAgentNames
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPut("/api/agents/{id}/name", async (string id, RenameFamilyAgent body, ICommandDispatcher commands, CancellationToken ct) =>
                (await commands.Dispatch(new Rename(id, body.DisplayName), ct)).ToHttp(_ => Results.NoContent()))
            .RequireAuthorization()
            .WithTags("FamilyAgents")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

    private static string Prefix(Guid family) => $"agent-display:{family:N}:";
    private static string Key(Guid family, string agent) => Prefix(family) + agent;

    public async Task<string?> FindAsync(Guid household, string agent, CancellationToken cancellationToken)
    {
        var key = Key(household, agent);
        var name = await db.Settings.AsNoTracking().Where(row => row.Key == key)
            .Select(row => row.Value).SingleOrDefaultAsync(cancellationToken);
        return string.IsNullOrEmpty(name) ? null : name;
    }

    public async Task<Dictionary<string, string>> ListAsync(Guid household, CancellationToken ct)
    {
        var prefix = Prefix(household);
        var names = await db.Settings.AsNoTracking().Where(row => row.Key.StartsWith(prefix) && row.Value != "")
            .Select(row => new { row.Key, row.Value }).ToListAsync(ct);
        return names.ToDictionary(row => row.Key[prefix.Length..], row => row.Value, StringComparer.Ordinal);
    }

    private Task SaveAsync(Guid household, string agent, string name, Guid user, CancellationToken ct) =>
        db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO platform.settings (key, value, updated_at, updated_by)
            VALUES ({Key(household, agent)}, {name}, {clock.GetUtcNow()}, {user})
            ON CONFLICT (key) DO UPDATE SET value = EXCLUDED.value, updated_at = EXCLUDED.updated_at, updated_by = EXCLUDED.updated_by
            """, ct);

    internal sealed record Rename(string Agent, string? DisplayName) : ICommand<CallResult<bool>>;

    internal sealed class Handler(ICurrentUser current, IUserFamilyAccessReader access, IHouseholdReader members,
        FamilyAgentNames names) : ICommandHandler<Rename, CallResult<bool>>
    {
        public async Task<CallResult<bool>> Handle(Rename command, CancellationToken ct)
        {
            if (current.UserId is not { } user) return CallResult<bool>.Failed(CallStatus.Unauthorized);
            if (await access.GetFamilyIdForUserAsync(user, ct) is not { } family
                || await members.FindMemberByAccountAsync(family, user, ct) is not { Role: "Adult", IsManager: true })
                return CallResult<bool>.Failed(CallStatus.Forbidden);
            if (AgentCatalogue.Find(command.Agent) is null)
                return CallResult<bool>.Failed(CallStatus.NotFound);

            var name = command.DisplayName?.Trim() ?? "";
            if (name.Length > 80 || name.Any(char.IsControl))
                return CallResult<bool>.Failed(CallStatus.Invalid);

            await names.SaveAsync(family, command.Agent, name, user, ct);
            return CallResult<bool>.Ok(true);
        }
    }
}
