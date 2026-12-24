using DomusMind.Modules.ModelGateway.Contracts;
using DomusMind.Modules.ModelGateway.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.ModelGateway;

/// <summary>Reads the core's record of model calls (schema "models") to say which endpoint answered an item.</summary>
internal sealed class ModelAnswers(ModelGatewayDbContext db) : IModelAnswers
{
    public async Task<ModelAnswerOrigin?> LastAnswerAsync(Guid itemId, int generation, CancellationToken cancellationToken)
    {
        var call = await db.ModelCalls.AsNoTracking()
            .Where(c => c.ItemId == itemId && c.Generation == generation && c.Status == ModelCallStatuses.Ok && c.EndpointName != null)
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new { c.EndpointName, c.IsStub })
            .FirstOrDefaultAsync(cancellationToken);
        return call is null ? null : new ModelAnswerOrigin(call.EndpointName!, call.IsStub);
    }
}
