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

internal static class GetFamily
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/families/{familyId:guid}", async (Guid familyId, ICurrentUser currentUser, IQueryDispatcher queries, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var response = await queries.Dispatch(new GetFamilyQuery(familyId, currentUser.UserId.Value), ct);
                return Results.Ok(response);
            }
            catch (FamilyException ex)
            {
                return FamilyEndpointErrors.Result(ex);
            }
        }).RequireAuthorization().WithTags("Families");
    }

    internal sealed record GetFamilyQuery(Guid FamilyId, Guid RequestedByUserId)
        : IQuery<FamilyResponse>;

    internal sealed class GetFamilyQueryHandler : IQueryHandler<GetFamilyQuery, FamilyResponse>
    {
        private readonly FamilyDbContext _dbContext;
        private readonly IFamilyAuthorizationService _authorizationService;

        public GetFamilyQueryHandler(
            FamilyDbContext dbContext,
            IFamilyAuthorizationService authorizationService)
        {
            _dbContext = dbContext;
            _authorizationService = authorizationService;
        }

        public async Task<FamilyResponse> Handle(GetFamilyQuery query, CancellationToken cancellationToken)
        {
            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                query.RequestedByUserId, query.FamilyId, cancellationToken);

            if (!canAccess)
                throw new FamilyException(FamilyErrorCode.AccessDenied, "Access to this family is denied.");

            var family = await _dbContext.Set<FamilyAggregate>()
                .AsNoTracking()
                .Include(f => f.Members)
                .SingleOrDefaultAsync(f => f.Id == FamilyId.From(query.FamilyId), cancellationToken);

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
