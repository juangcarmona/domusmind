using DomusMind.Modules.Family.Contracts;
using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;

namespace DomusMind.Modules.Family;

/// <summary>What every person of a household needs, checked in the same way wherever a person is added or changed.</summary>
internal sealed record PersonDetails(MemberName Name, MemberRole Role)
{
    internal static PersonDetails Create(string name, string role, bool isManager, DateOnly? birthDate)
    {
        PersonDetails details;
        try
        {
            details = new(MemberName.Create(name), MemberRole.Create(role));
        }
        catch (ArgumentException ex)
        {
            throw new FamilyException(FamilyErrorCode.InvalidInput, ex.Message);
        }

        if (isManager && !details.Role.Equals(MemberRole.Adult))
            throw new FamilyException(FamilyErrorCode.InvalidInput, "Manager role can only be assigned to adult members.");
        if (birthDate >= DateOnly.FromDateTime(DateTime.UtcNow))
            throw new FamilyException(FamilyErrorCode.InvalidInput, "Birth date must be in the past.");
        return details;
    }

    /// <summary>A pet belongs to the household and never uses DomusMind.</summary>
    internal static void RequireCanHaveAccess(FamilyMember member)
    {
        if (member.Role.Equals(MemberRole.Pet))
            throw new FamilyException(FamilyErrorCode.InvalidInput, "A pet cannot have access.");
    }
}
