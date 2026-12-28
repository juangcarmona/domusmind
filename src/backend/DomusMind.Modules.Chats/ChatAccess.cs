using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Chats.Contracts;
using Microsoft.AspNetCore.Http;
using DomusMind.Modules.Family.Contracts;

namespace DomusMind.Modules.Chats;

/// <summary>Shared household lookups and HTTP error mapping for the Chat use cases.</summary>
internal static class ChatAccess
{
    internal const string Route = "/api/chats";
    internal const string Tag = "Chats";

    internal static async Task<IReadOnlyList<HouseholdMember>> RequireHouseholdAsync(
        IHouseholdReader household, Guid familyId, CancellationToken cancellationToken) =>
        await household.GetMembersAsync(familyId, cancellationToken)
        ?? throw new KeyNotFoundException("Household was not found.");

    internal static async Task RequireFamilyAccessAsync(IFamilyAuthorizationService authorization,
        Guid userId, Guid familyId, CancellationToken cancellationToken)
    {
        if (!await authorization.CanAccessFamilyAsync(userId, familyId, cancellationToken))
            throw new UnauthorizedAccessException();
    }

    /// <summary>Maps the handler exceptions to the status codes the Chats controller returned.</summary>
    internal static async Task<IResult> Respond(Func<Task<IResult>> action)
    {
        try { return await action(); }
        catch (UnauthorizedAccessException) { return Results.Forbid(); }
        catch (KeyNotFoundException ex) { return Results.NotFound(new { error = ex.Message }); }
        catch (ArgumentException ex) { return Results.BadRequest(new { error = ex.Message }); }
    }
}
