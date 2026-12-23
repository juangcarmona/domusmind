using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.MealPlanning;
using DomusMind.Domain.Family;

namespace DomusMind.Application.Features.MealPlanning.GetMealPlansForAgenda;

public sealed class GetMealPlansForAgendaQueryHandler
    : IQueryHandler<GetMealPlansForAgendaQuery, MealPlansForAgendaResponse>
{
    private readonly IDomusMindDbContext _dbContext;
    private readonly IFamilyAuthorizationService _authorizationService;

    public GetMealPlansForAgendaQueryHandler(
        IDomusMindDbContext dbContext,
        IFamilyAuthorizationService authorizationService)
    {
        _dbContext = dbContext;
        _authorizationService = authorizationService;
    }

    public async Task<MealPlansForAgendaResponse> Handle(
        GetMealPlansForAgendaQuery query,
        CancellationToken cancellationToken)
    {
        var canAccess = await _authorizationService.CanAccessFamilyAsync(
            query.RequestedByUserId, query.FamilyId, cancellationToken);
        if (!canAccess)
            throw new UnauthorizedAccessException("Access to this family is denied.");

        var familyId = FamilyId.From(query.FamilyId);
        return await MealPlansForAgendaProjection.ReadAsync(_dbContext, familyId, query.WeekStart, cancellationToken);
    }
}
