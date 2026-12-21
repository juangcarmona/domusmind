using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.Lists;
using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Lists.GetFamilyLists;

public sealed class GetFamilyListsQueryHandler
    : IQueryHandler<GetFamilyListsQuery, GetFamilyListsResponse>
{
    private readonly IDomusMindDbContext _dbContext;
    private readonly IFamilyAuthorizationService _authorizationService;

    public GetFamilyListsQueryHandler(
        IDomusMindDbContext dbContext,
        IFamilyAuthorizationService authorizationService)
    {
        _dbContext = dbContext;
        _authorizationService = authorizationService;
    }

    public async Task<GetFamilyListsResponse> Handle(
        GetFamilyListsQuery query,
        CancellationToken cancellationToken)
    {
        var canAccess = await _authorizationService.CanAccessFamilyAsync(
            query.RequestedByUserId, query.FamilyId, cancellationToken);

        if (!canAccess)
            throw new ListException(ListErrorCode.AccessDenied, "Access to this family is denied.");

        var familyId = FamilyId.From(query.FamilyId);

        var summaries = await _dbContext.Set<SharedList>()
            .AsNoTracking()
            .Where(l => l.FamilyId == familyId && !l.IsArchived)
            .OrderBy(l => l.CreatedAtUtc)
            .Select(l => new ListSummary(
                l.Id.Value,
                l.Name.Value,
                l.Kind.Value,
                l.AreaId.HasValue ? l.AreaId.Value.Value : (Guid?)null,
                l.LinkedEntityType == "CalendarEvent" ? l.LinkedEntityId : null,
                l.Items.Count(item => !item.Checked),
                l.Items.Count,
                l.LinkedEntityType,
                l.LinkedEntityId))
            .ToListAsync(cancellationToken);

        return new GetFamilyListsResponse(summaries);
    }
}
