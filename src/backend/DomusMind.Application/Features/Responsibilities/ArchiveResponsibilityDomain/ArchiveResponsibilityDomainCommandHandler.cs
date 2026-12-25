using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.Responsibilities;
using DomusMind.Domain.Responsibilities;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Responsibilities.ArchiveResponsibilityDomain;

public sealed class ArchiveResponsibilityDomainCommandHandler
    : ICommandHandler<ArchiveResponsibilityDomainCommand, ArchiveResponsibilityDomainResponse>
{
    private readonly IDomusMindDbContext _dbContext;
    private readonly IEventLogWriter _eventLogWriter;
    private readonly IFamilyAuthorizationService _authorizationService;

    public ArchiveResponsibilityDomainCommandHandler(
        IDomusMindDbContext dbContext,
        IEventLogWriter eventLogWriter,
        IFamilyAuthorizationService authorizationService)
    {
        _dbContext = dbContext;
        _eventLogWriter = eventLogWriter;
        _authorizationService = authorizationService;
    }

    public async Task<ArchiveResponsibilityDomainResponse> Handle(
        ArchiveResponsibilityDomainCommand command,
        CancellationToken cancellationToken)
    {
        var area = await _dbContext.Set<ResponsibilityDomain>()
            .SingleOrDefaultAsync(d => d.Id == ResponsibilityDomainId.From(command.ResponsibilityDomainId), cancellationToken);
        if (area is null)
            throw new ResponsibilitiesException(ResponsibilitiesErrorCode.ResponsibilityDomainNotFound, "Area was not found.");

        var canAccess = await _authorizationService.CanAccessFamilyAsync(
            command.RequestedByUserId, area.FamilyId.Value, cancellationToken);
        if (!canAccess)
            throw new ResponsibilitiesException(ResponsibilitiesErrorCode.AccessDenied, "Access to this family is denied.");

        if (area.IsArchived)
            throw new ResponsibilitiesException(ResponsibilitiesErrorCode.AlreadyArchived, "Area is already archived.");

        // Tasks reacts to ResponsibilityDomainArchived and clears its references (BR-TASKS-ARCHIVED-AREA-CLEARED).
        area.Archive();

        await _eventLogWriter.WriteAsync([area], cancellationToken);
        area.ClearDomainEvents();

        return new ArchiveResponsibilityDomainResponse(area.Id.Value);
    }
}
