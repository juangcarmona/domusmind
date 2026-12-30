using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.Family;
using DomusMind.Domain.Family;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Family.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using FamilyAggregate = DomusMind.Domain.Family.Family;

namespace DomusMind.Modules.Family;

internal static class GetMyFamily
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/families/mine", async (ICurrentUser currentUser, IQueryDispatcher queries, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var response = await queries.Dispatch(new GetMyFamilyQuery(currentUser.UserId.Value), ct);
                return Results.Ok(response);
            }
            catch (FamilyException ex) when (ex.Code == FamilyErrorCode.FamilyNotFound)
            {
                return Results.NotFound();
            }
            catch (FamilyException ex)
            {
                return FamilyEndpointErrors.Result(ex);
            }
        }).RequireAuthorization().WithTags("Families");
    }

    internal sealed record GetMyFamilyQuery(Guid RequestedByUserId)
        : IQuery<FamilyResponse>;

    internal sealed class GetMyFamilyQueryHandler : IQueryHandler<GetMyFamilyQuery, FamilyResponse>
    {
        private readonly FamilyDbContext _dbContext;
        private readonly IUserFamilyAccessReader _familyAccessReader;

        public GetMyFamilyQueryHandler(
            FamilyDbContext dbContext,
            IUserFamilyAccessReader familyAccessReader)
        {
            _dbContext = dbContext;
            _familyAccessReader = familyAccessReader;
        }

        public async Task<FamilyResponse> Handle(GetMyFamilyQuery query, CancellationToken cancellationToken)
        {
            var familyId = await _familyAccessReader.GetFamilyIdForUserAsync(
                query.RequestedByUserId, cancellationToken);

            if (!familyId.HasValue)
                throw new FamilyException(FamilyErrorCode.FamilyNotFound, "No family found for this user.");

            var family = await _dbContext.Set<FamilyAggregate>()
                .AsNoTracking()
                .Include(f => f.Members)
                .SingleOrDefaultAsync(f => f.Id == FamilyId.From(familyId.Value), cancellationToken);

            if (family is null)
                throw new FamilyException(FamilyErrorCode.FamilyNotFound, "Family was not found.");

            return new FamilyResponse(
                family.Id.Value,
                family.Name.Value,
                family.PrimaryLanguageCode,
                family.CreatedAtUtc,
                family.Members.Count,
                family.FirstDayOfWeek,
                family.DateFormatPreference,
                family.TimeZoneId,
                family.IconPng,
                family.QuietHoursStart.ToString("HH:mm"),
                family.QuietHoursEnd.ToString("HH:mm"));
        }
    }
}
