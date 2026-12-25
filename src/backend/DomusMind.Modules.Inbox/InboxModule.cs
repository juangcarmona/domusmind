using Microsoft.EntityFrameworkCore;
using DomusMind.Application.Features.Inbox;
using DomusMind.Application.Features.Inbox.Execute;
using DomusMind.Application.Features.Inbox.FromAssistant;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Domain.Inbox.Events;
using DomusMind.Domain.Chats.Events;
using DomusMind.Modules.Inbox.Contracts;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Modules.Inbox.Interpretation;
using DomusMind.Modules.Inbox.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Modules.Inbox;

public static class InboxModule
{
    public static IServiceCollection AddInboxHandlers(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<CaptureInboxItem.Command, InboxItemModel>, CaptureInboxItem.Handler>();
        services.AddScoped<IQueryHandler<GetInboxItems.Query, IReadOnlyList<InboxItemModel>>, GetInboxItems.Handler>();
        services.AddScoped<IQueryHandler<GetInboxItem.Query, InboxItemModel?>, GetInboxItem.Handler>();
        services.AddScoped<ICommandHandler<InterpretInboxItem.Command, InboxItemModel>, InterpretInboxItem.Handler>();
        services.AddScoped<IInboxInterpreter, InboxInterpreterRouter>();
        services.AddScoped<ICommandHandler<RefineInboxProposal.Command, InboxItemModel>, RefineInboxProposal.Handler>();
        services.AddScoped<ICommandHandler<RejectInboxProposal.Command, InboxItemModel>, RejectInboxProposal.Handler>();
        services.AddScoped<ICommandHandler<MarkInboxProposalApplied.Command, InboxItemModel>, MarkInboxProposalApplied.Handler>();
        services.AddScoped<ICommandHandler<ApproveInboxProposal.Command, InboxItemModel>, ApproveInboxProposal.Handler>();
        services.AddScoped<IDomainEventHandler<InboxProposalApproved>, ExecuteApprovedInboxProposalHandler>();
        services.AddScoped<IDomainEventHandler<AssistantProposalRequested>, StageAssistantProposalHandler>();
        return services;
    }

    public static IEndpointRouteBuilder MapInboxEndpoints(this IEndpointRouteBuilder routes)
    {
        GetInboxItems.MapEndpoint(routes);
        CaptureInboxItem.MapEndpoint(routes);
        InterpretInboxItem.MapEndpoint(routes);
        RejectInboxProposal.MapEndpoint(routes);
        RefineInboxProposal.MapEndpoint(routes);
        ApproveInboxProposal.MapEndpoint(routes);
        GetInboxInterpreter.MapEndpoint(routes);
        return routes;
    }

    public static IServiceCollection AddInboxPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("domusmind");
        services.AddDbContext<InboxDbContext>(options => InboxPersistence.Configure(options, connectionString));
        services.AddScoped<IEventLogCommitParticipant, InboxEventCommitParticipant>();
        return services;
    }

    public static async Task MigrateInboxAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<InboxDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }

    public static IServiceCollection AddInboxInterpretation(this IServiceCollection services)
    {
        services.AddHttpClient(nameof(OllamaInboxInterpreter)).ConfigureHttpClient(client =>
            client.Timeout = TimeSpan.FromMinutes(2));
        services.AddHttpClient(nameof(OpenAiCompatibleInboxInterpreter)).ConfigureHttpClient(client =>
            client.Timeout = TimeSpan.FromMinutes(2));
        services.AddScoped<IInboxInterpreterProvider, OllamaInboxInterpreter>();
        services.AddScoped<IInboxInterpreterProvider, OpenAiCompatibleInboxInterpreter>();
        return services;
    }
}
