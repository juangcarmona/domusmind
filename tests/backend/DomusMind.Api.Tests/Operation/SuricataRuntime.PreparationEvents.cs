using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Infrastructure.Events;
using DomusMind.Infrastructure.Messaging;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Operation;

internal sealed partial class SuricataRuntime
{
    private static void ConfigurePreparationEvents(IServiceCollection services, string connection)
    {
        services.AddDbContext<DomusMindDbContext>(o => o.UseNpgsql(connection));
        services.AddScoped<IDomusMindDbContext>(s => s.GetRequiredService<DomusMindDbContext>());
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
        services.AddScoped<IEventLogWriter, EventLogWriter>();
        services.AddScoped<DomusMind.Modules.Operation.Contracts.IRepositoryPreparationEventTransactions,
            DomusMind.Infrastructure.Operation.RepositoryPreparationEventTransactions>();
    }
}
