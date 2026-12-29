using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Responsibilities;
using DomusMind.Modules.Responsibilities.Contracts;
using DomusMind.Modules.Responsibilities.Persistence;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using DomusMind.Modules.Family.Contracts;

namespace DomusMind.Modules.Responsibilities;

/// <summary>Shared lookups, authorization and HTTP error mapping for the Area use cases.</summary>
internal static class AreaAccess
{
    internal const string Route = "/api/responsibility-domains";
    internal const string Tag = "ResponsibilityDomains";

    internal static async Task RequireFamily(IFamilyAuthorizationService authorization, Guid userId,
        Guid familyId, CancellationToken cancellationToken)
    {
        if (!await authorization.CanAccessFamilyAsync(userId, familyId, cancellationToken))
            throw new ResponsibilitiesException(ResponsibilitiesErrorCode.AccessDenied, "Access to this family is denied.");
    }

    /// <summary>Loads a tracked Area and checks that the user can access its household.</summary>
    internal static async Task<ResponsibilityDomain> Load(ResponsibilitiesDbContext db,
        IFamilyAuthorizationService authorization, Guid areaId, Guid userId, string notFoundMessage,
        CancellationToken cancellationToken)
    {
        var id = ResponsibilityDomainId.From(areaId);
        var area = await db.Areas.SingleOrDefaultAsync(d => d.Id == id, cancellationToken)
            ?? throw new ResponsibilitiesException(ResponsibilitiesErrorCode.ResponsibilityDomainNotFound, notFoundMessage);
        await RequireFamily(authorization, userId, area.FamilyId.Value, cancellationToken);
        return area;
    }

    internal static async Task<IReadOnlyList<HouseholdMember>> Members(IHouseholdReader reader,
        Guid familyId, CancellationToken cancellationToken)
        => await reader.GetMembersAsync(familyId, cancellationToken)
            ?? throw new ResponsibilitiesException(ResponsibilitiesErrorCode.AccessDenied, "Family not found.");

    /// <summary>Refuses someone who cannot be accountable: a person of another household, or a pet.</summary>
    internal static async Task RequirePerson(IHouseholdReader reader, Guid familyId, Guid memberId, CancellationToken cancellationToken)
    {
        if (await reader.FindMemberAsync(familyId, memberId, cancellationToken) is not { Role: not "Pet" })
            throw new ResponsibilitiesException(ResponsibilitiesErrorCode.InvalidInput, "Only a person of this household can own or support an Area.");
    }

    internal static IResult Error(ResponsibilitiesException error) => Results.Json(new { error = error.Message },
        statusCode: error.Code switch
        {
            ResponsibilitiesErrorCode.ResponsibilityDomainNotFound => 404,
            ResponsibilitiesErrorCode.MemberNotFound => 404,
            ResponsibilitiesErrorCode.AccessDenied => 403,
            ResponsibilitiesErrorCode.DuplicateSecondaryOwner => 409,
            ResponsibilitiesErrorCode.AlreadyArchived => 409,
            ResponsibilitiesErrorCode.InvalidInput => 400,
            _ => 500,
        });
}
