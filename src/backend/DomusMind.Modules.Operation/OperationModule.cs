using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Modules.Operation.Recipes;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Node.Protocol;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Operation;

/// <summary>
/// Composition entry point of the Operation module (ADR-0023): node registry, grants, requests and observations in the schema
/// "operation". The only public entry point of the implementation assembly (the EF migration is public only because EF requires it).
/// </summary>
public static class OperationModule
{
    public static Task<HomeDirectoryModel?> ReadHomeDirectoryAsync(IQueryDispatcher queries, Guid familyId, Guid userId,
        CancellationToken ct) => queries.Dispatch(new ListHomeDirectory.Query(familyId, userId), ct);

    /// <summary>Registers services, the persistence, and, when configured, the mutual TLS node listener. One call from Program.cs.</summary>
    public static WebApplicationBuilder AddOperationModule(this WebApplicationBuilder builder)
    {
        builder.Services.AddOperationModule(builder.Configuration);
        builder.Services.AddOperationPersistence(builder.Configuration);
        var options = OperationOptions.From(builder.Configuration);
        if (options.NodeEndpoint.Enabled)
        {
            builder.WebHost.ConfigureKestrel(kestrel => kestrel.ConfigureOperationNodeEndpoint(options));
            builder.Services.AddHostedService<RecipeScheduler>();
        }

        return builder;
    }

    /// <summary>Handlers, validators, options, the operator policy and the node boundary. No persistence and no listener.</summary>
    public static IServiceCollection AddOperationModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<OperationOptions>().Bind(configuration.GetSection(OperationOptions.Section));
        services.TryAddSingleton(TimeProvider.System);
        services.AddAuthorization();
        services.AddOptions<NodeOperatorOptions>().Bind(configuration.GetSection(NodeOperatorOptions.Section));
        services.AddOptions<AuthorizationOptions>().Configure<IOptions<NodeOperatorOptions>>(NodeOperatorPolicy.Configure);
        services.AddOptions<OperationHomeOperatorOptions>().Bind(configuration.GetSection(OperationHomeOperatorOptions.Section));
        services.AddOptions<AuthorizationOptions>().Configure<IOptions<OperationHomeOperatorOptions>>(OperationHomeOperatorPolicy.Configure);
        services.AddSingleton<IStartupFilter, NodeBoundaryStartupFilter>();
        services.TryAddScoped<IOperatorAgentGate, AuthorityOperatorAgentGate>();
        services.AddScoped<DomusMind.Application.Abstractions.Persistence.IEventLogCommitParticipant, OperationEventCommitParticipant>();
        services.AddScoped<IConfirmedRepositoryPreparations, ConfirmedRepositoryPreparations>();
        services.AddScoped<IRepositoryPreparationAuthority, RepositoryPreparationAuthority>();
        services.AddScoped<OperatorRepositoryAccess>();
        services.AddScoped<RepositoryMutation>();
        services.AddScoped<OperatorApplicationAccess>();
        services.AddScoped<ApplicationPreparationEvidence>();
        services.AddScoped<IConfirmedRepositoryApplications, ConfirmedRepositoryApplications>();
        services.AddScoped<IRepositoryApplicationAuthority, RepositoryApplicationAuthority>();
        services.AddScoped<ICommandHandler<ProposeRepositoryApplication.Command, RepositoryApplicationPreview>, ProposeRepositoryApplication.Handler>();
        services.AddScoped<ICommandHandler<ConfirmRepositoryApplication.Command, RepositoryApplicationAccepted>, ConfirmRepositoryApplication.Handler>();
        services.AddScoped<IQueryHandler<GetRepositoryApplicationProfile.Query, RepositoryApplicationProfile>, GetRepositoryApplicationProfile.Handler>();
        services.AddScoped<IQueryHandler<ReadRepositoryApplication.Query, RepositoryApplicationRequestView>, ReadRepositoryApplication.Handler>();
        services.AddScoped<ICommandHandler<ReportApplicationAvailability.Command, Done>, ReportApplicationAvailability.Handler>();
        services.AddScoped<ICommandHandler<RequestRepositoryApplication.Command, DomusMind.Agents.Contracts.RepositoryApplicationProgress>, RequestRepositoryApplication.Handler>();
        services.AddScoped<ICommandHandler<ClaimRepositoryApplication.Command, RepositoryApplicationDelivery>, ClaimRepositoryApplication.Handler>();
        services.AddScoped<ICommandHandler<StoreApplicationReceipt.Command, Done>, StoreApplicationReceipt.Handler>();
        services.AddScoped<ICommandHandler<AttachApplicationReceipt.Command, bool>, AttachApplicationReceipt.Handler>();
        services.AddScoped<ICommandHandler<ProposeRepositoryPreparation.Command, RepositoryPreparationPreview>, ProposeRepositoryPreparation.Handler>();
        services.AddScoped<ICommandHandler<ConfirmRepositoryPreparation.Command, RepositoryPreparationAccepted>, ConfirmRepositoryPreparation.Handler>();
        services.AddScoped<ICommandHandler<RequestRepositoryPreparation.Command, RepositoryPreparationProgress>, RequestRepositoryPreparation.Handler>();
        services.AddScoped<IQueryHandler<GetRepositoryPreparationProfile.Query, RepositoryPreparationProfile>, GetRepositoryPreparationProfile.Handler>();
        services.AddScoped<IQueryHandler<ReadRepositoryPreparation.Query, RepositoryPreparationRequestView>, ReadRepositoryPreparation.Handler>();
        services.AddScoped<ICommandHandler<ClaimRepositoryPreparation.Command, RepositoryPreparationDelivery>, ClaimRepositoryPreparation.Handler>();
        services.AddScoped<ICommandHandler<StorePreparationArtifact.Command, Done>, StorePreparationArtifact.Handler>();
        services.AddScoped<ICommandHandler<AttachPreparationReceipt.Command, bool>, AttachPreparationReceipt.Handler>();
        services.AddScoped<ICommandHandler<ReportRepositoryAvailability.Command, Done>, ReportRepositoryAvailability.Handler>();
        services.AddScoped<OperatorNodeReadAccess>();
        services.AddScoped<IOperatorNodeAccess>(sp => sp.GetRequiredService<OperatorNodeReadAccess>());
        services.AddScoped<OperatorNodeExecutionAccess>();
        services.AddScoped<IOperatorNodeExecutionAccess>(sp => sp.GetRequiredService<OperatorNodeExecutionAccess>());
        services.AddScoped<ICommandHandler<ReadOperatorNode.Command, NodeDiagnosisResponse>, ReadOperatorNode.Handler>();
        services.AddScoped<ICommandHandler<RequestIsolatedDiagnosis.Command, IsolatedNodeDiagnosisResponse>, RequestIsolatedDiagnosis.Handler>();
        services.AddScoped<ICommandHandler<ReportExecutionAvailability.Command, Done>, ReportExecutionAvailability.Handler>();
        services.AddScoped<ICommandHandler<ClaimNodeExecution.Command, NodeExecutionDelivery>, ClaimNodeExecution.Handler>();
        services.AddScoped<ICommandHandler<RenewNodeExecution.Command, NodeExecutionContinuation>, RenewNodeExecution.Handler>();
        services.AddScoped<ICommandHandler<ReportExecutionEvent.Command, NodeExecutionAcknowledgement>, ReportExecutionEvent.Handler>();
        services.AddScoped<ICommandHandler<StoreExecutionArtifact.Command, Done>, StoreExecutionArtifact.Handler>();
        services.AddScoped<ICommandHandler<ConfirmExecutionStopped.Command, Done>, ConfirmExecutionStopped.Handler>();
        services.AddScoped<IQueryHandler<ReadExecutionRecovery.Query, NodeExecutionRecovery[]>, ReadExecutionRecovery.Handler>();
        services.AddScoped<ICommandHandler<CompleteExecutionModel.Command, DomusMind.Modules.ModelGateway.Contracts.WorkChatCompletionResponse>, CompleteExecutionModel.Handler>();

        services.AddScoped<ICommandHandler<RegisterNode.Command, RegisterNode.Response>, RegisterNode.Handler>();
        services.AddScoped<IValidator<RegisterNode.Command>, RegisterNode.Validator>();
        services.AddScoped<ICommandHandler<CreateEnrolmentToken.Command, CreateEnrolmentToken.Response>, CreateEnrolmentToken.Handler>();
        services.AddScoped<ICommandHandler<DisableNode.Command, Done>, DisableNode.Handler>();
        services.AddScoped<ICommandHandler<GrantCapability.Command, Done>, GrantCapability.Handler>();
        services.AddScoped<ICommandHandler<RevokeCapability.Command, Done>, RevokeCapability.Handler>();
        services.AddScoped<ICommandHandler<RequestReading.Command, RequestReading.Response>, RequestReading.Handler>();
        services.AddScoped<ICommandHandler<Enrol.Command, Enrol.Response>, Enrol.Handler>();
        services.AddScoped<ICommandHandler<ClaimRequests.Command, ClaimRequests.Response>, ClaimRequests.Handler>();
        services.AddScoped<ICommandHandler<ReportResult.Command, Done>, ReportResult.Handler>();
        services.AddScoped<IValidator<ReportResult.Command>, ReportResult.Validator>();
        services.AddScoped<IQueryHandler<ProposeChange.Query, ProposeChange.Response>, ProposeChange.Handler>();
        services.AddScoped<ICommandHandler<ConfirmChange.Command, ConfirmChange.Response>, ConfirmChange.Handler>();
        services.AddScoped<ICommandHandler<RequestChange.Command, RequestChange.Response>, RequestChange.Handler>();
        services.AddScoped<IQueryHandler<ListNodes.Query, ListNodes.Response>, ListNodes.Handler>();
        services.AddScoped<IQueryHandler<ListCapabilities.Query, ListCapabilities.Response>, ListCapabilities.Handler>();

        services.AddRecipes();

        // Homes: the disclosure and opening by a manager, and the read through the public port (BR-HOME-ACCESS).
        services.AddScoped<IQueryHandler<ListHomes.Query, ListHomes.Response>, ListHomes.Handler>();
        services.AddScoped<IQueryHandler<ListHomeDirectory.Query, HomeDirectoryModel?>, ListHomeDirectory.Handler>();
        services.AddScoped<ICommandHandler<AssignHomeConnection.Command, Done>, AssignHomeConnection.Handler>();
        services.AddScoped<ICommandHandler<OpenHome.Command, Done>, OpenHome.Handler>();
        services.AddScoped<ICommandHandler<CloseHome.Command, Done>, CloseHome.Handler>();
        services.AddScoped<HomeEntityChanges>();
        services.AddScoped<HomeOperatorChanges>();
        services.AddScoped<ICommandHandler<RegisterHomeConnection.Command, Done>, RegisterHomeConnection.Handler>();
        services.AddScoped<IQueryHandler<ListOperatorHomeConnections.Query, IReadOnlyList<ListOperatorHomeConnections.HomeModel>>, ListOperatorHomeConnections.Handler>();
        services.AddScoped<IQueryHandler<ListRegistrableHomeConnections.Query, IReadOnlyList<ListRegistrableHomeConnections.MappingModel>>, ListRegistrableHomeConnections.Handler>();
        services.AddScoped<ICommandHandler<ReviewHomeReadState.Command, Done>, ReviewHomeReadState.Handler>();
        services.AddScoped<ICommandHandler<VerifyHomeReadState.Command, VerifyHomeReadState.Response>, VerifyHomeReadState.Handler>();
        services.AddScoped<ICommandHandler<ReviewHomeAreas.Command, Done>, ReviewHomeAreas.Handler>();
        services.AddScoped<HomeAreaSuggestionsReader>();
        services.AddScoped<HomeClassificationPlanner>();
        services.AddScoped<HomeClassificationOffers>();
        services.AddScoped<ICommandHandler<SaveSuggestedHomeRooms.Command, Done>, SaveSuggestedHomeRooms.Handler>();
        services.AddScoped<IQueryHandler<PreviewHomeAreas.Query, PreviewHomeAreas.Response>, PreviewHomeAreas.Handler>();
        services.AddScoped<ICommandHandler<ReviewHomeCatalogue.Command, Done>, ReviewHomeCatalogue.Handler>();
        services.AddScoped<ICommandHandler<DiscoverHomeCatalogue.Command, DiscoverHomeCatalogue.Response>, DiscoverHomeCatalogue.Handler>();
        services.AddScoped<ICommandHandler<ReviewHomeCamera.Command, Done>, ReviewHomeCamera.Handler>();
        services.AddScoped<ICommandHandler<VerifyHomeCamera.Command, VerifyHomeCamera.Response>, VerifyHomeCamera.Handler>();
        services.AddScoped<IQueryHandler<PreviewHomeServices.Query, PreviewHomeServices.Response>, PreviewHomeServices.Handler>();
        services.AddScoped<IQueryHandler<ReadHomeCamera.List, IReadOnlyList<ReadHomeCamera.CameraModel>>, ReadHomeCamera.Handler>();
        services.AddScoped<IQueryHandler<ReadHomeCamera.Snapshot, HomeCameraImage>, ReadHomeCamera.Handler>();
        services.AddScoped<ICommandHandler<EnableHomeConnection.Command, Done>, EnableHomeConnection.Handler>();
        services.AddScoped<ICommandHandler<ClassifyHomeEntities.Command, Done>, ClassifyHomeEntities.Handler>();
        services.AddScoped<ICommandHandler<ClassifyHomeEntity.Command, Done>, ClassifyHomeEntity.Handler>();
        services.AddScoped<ICommandHandler<RestrictHomeEntity.Command, Done>, RestrictHomeEntity.Handler>();
        services.AddScoped<IQueryHandler<ReadHome.Query, HomeReadToolResponse>, ReadHome.Handler>();
        services.AddScoped<IValidator<ReadHome.Query>, ReadHome.Validator>();
        services.AddScoped<IQueryHandler<ListAgentHomeEntities.Query, HomeEntitiesToolResponse>, ListAgentHomeEntities.Handler>();
        services.AddScoped<IValidator<ListAgentHomeEntities.Query>, ListAgentHomeEntities.Validator>();
        services.AddScoped<IQueryHandler<InspectAgentHomeSetup.Query, HomeSetupToolResponse?>, InspectAgentHomeSetup.Handler>();
        services.AddScoped<IValidator<InspectAgentHomeSetup.Query>, InspectAgentHomeSetup.Validator>();
        services.AddScoped<ICommandHandler<OfferHomeAction.Command, HomeActionToolResponse>, OfferHomeAction.Handler>();
        services.AddScoped<IValidator<OfferHomeAction.Command>, OfferHomeAction.Validator>();
        services.Configure<HomeActionOptions>(configuration.GetSection(HomeActionOptions.Section));
        services.AddOptions<HomeAssistantReadOptions>().Bind(configuration.GetSection(HomeAssistantReadOptions.Section));
        services.AddSingleton<HomeAssistantPrivateMeterFactory>();
        services.AddHttpClient(HomeAssistantReadTransport.ClientName, client =>
        {
            client.Timeout = HomeAssistantReadTransport.RequestTimeout;
            client.MaxResponseContentBufferSize = 128 * 1024;
        }).RemoveAllLoggers().ConfigurePrimaryHttpMessageHandler(provider => new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            UseProxy = false,
            ActivityHeadersPropagator = null,
            MeterFactory = provider.GetRequiredService<HomeAssistantPrivateMeterFactory>(),
        });
        services.AddSingleton<HomeAssistantReadTransport>();
        services.TryAddSingleton<IHomeAreaPreviewAdapter>(sp => sp.GetRequiredService<HomeAssistantReadTransport>());
        services.TryAddSingleton<IHomeDiscoveryAdapter>(sp => sp.GetRequiredService<HomeAssistantReadTransport>());
        services.TryAddSingleton<IHomeDeviceClassReader>(sp => sp.GetRequiredService<HomeAssistantReadTransport>());
        services.TryAddSingleton<IHomeReadingAdapter>(sp => sp.GetRequiredService<HomeAssistantReadTransport>());
        services.AddHomeConversations();
        if (string.Equals(configuration["Operation:HomeAssistant:Adapter"], "simulated", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<SimulatedHomeAssistant>();
            services.Replace(ServiceDescriptor.Singleton<IHomeReadingAdapter>(sp => sp.GetRequiredService<SimulatedHomeAssistant>()));
            services.Replace(ServiceDescriptor.Singleton<IHomeActionAdapter>(sp => sp.GetRequiredService<SimulatedHomeAssistant>()));
        }

        return services;
    }

    /// <summary>
    /// Registers the public port conversations use to read homes. The household facts it needs come from the core's
    /// <c>IHomeMembers</c>. The standalone port has no transport unless the host supplies one.
    /// </summary>
    public static IServiceCollection AddHomeConversations(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<IHomeReadingAdapter, UnreachableHomeAssistant>();
        services.TryAddScoped<Func<OperationDbContext>>(sp =>
        {
            var options = sp.GetRequiredService<DbContextOptions<OperationDbContext>>();
            return () => new OperationDbContext(options);
        });
        services.TryAddSingleton<IHomeActionAdapter>(sp => sp.GetRequiredService<IHomeReadingAdapter>() as IHomeActionAdapter ?? new UnreachableHomeAssistant());
        services.AddOptions<HomeActionOptions>();
        services.TryAddScoped<IAssignedHomeReader, AssignedHomeReader>();
        services.TryAddScoped<IHomeConversations, HomeConversations>();
        services.TryAddScoped<IHomeReferenceTargets, HomeReferenceTargets>();
        services.TryAddScoped<IHomeActions, HomeActions>();
        return services;
    }

    /// <summary>Registers the module DbContext (schema "operation").</summary>
    public static IServiceCollection AddOperationPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("domusmind");
        services.AddDbContext<OperationDbContext>(options => OperationPersistence.Configure(options, connectionString));
        return services;
    }

    /// <summary>
    /// Maps the operator group under /api/operation (operator policy), the agent group under /api/agent/operation (work token policy, then the operator agent gate decides from the token subject) and, when the node listener is configured, the node group
    /// (the host filter narrows it to that listener's port; <see cref="NodeBoundaryMiddleware"/> answers 404 for /node on any other local port, because the Host header is client-supplied).
    /// </summary>
    public static IEndpointRouteBuilder MapOperationEndpoints(this IEndpointRouteBuilder routes)
    {
        var operatorGroup = routes.MapGroup("/api/operation")
            .RequireAuthorization(OperationPolicies.Operator)
            .WithTags("Operation");
        RegisterNode.MapEndpoint(operatorGroup);
        CreateEnrolmentToken.MapEndpoint(operatorGroup);
        DisableNode.MapEndpoint(operatorGroup);
        GrantCapability.MapEndpoint(operatorGroup);
        RevokeCapability.MapEndpoint(operatorGroup);
        ListNodes.MapEndpoint(operatorGroup);
        ListCapabilities.MapEndpoint(operatorGroup);
        ConfirmChange.MapEndpoint(operatorGroup);
        operatorGroup.MapRecipes();
        var homeOperatorGroup = routes.MapGroup("/api/operation")
            .RequireAuthorization(OperationHomeOperatorPolicy.Name)
            .WithTags("Operation");
        AssignHomeConnection.MapEndpoint(homeOperatorGroup);
        RegisterHomeConnection.MapEndpoint(homeOperatorGroup);
        ListOperatorHomeConnections.MapEndpoint(homeOperatorGroup);
        ListRegistrableHomeConnections.MapEndpoint(homeOperatorGroup);
        ReviewHomeReadState.MapEndpoint(homeOperatorGroup);
        VerifyHomeReadState.MapEndpoint(homeOperatorGroup);
        ReviewHomeAreas.MapEndpoint(homeOperatorGroup);
        ReviewHomeCatalogue.MapEndpoint(homeOperatorGroup);
        DiscoverHomeCatalogue.MapEndpoint(homeOperatorGroup);
        ReviewHomeCamera.MapEndpoint(homeOperatorGroup);
        VerifyHomeCamera.MapEndpoint(homeOperatorGroup);
        PreviewHomeServices.MapEndpoint(homeOperatorGroup);
        EnableHomeConnection.MapEndpoint(homeOperatorGroup);

        // ADR-0022 decision 4: the agent route group serves only the agent principal; the gate decides before any handler runs.
        var agentGroup = routes.MapGroup("/api/agent/operation")
            .RequireAuthorization(AgentWorkAccess.Policy)
            .AddEndpointFilter(async (invocation, next) =>
            {
                var http = invocation.HttpContext;
                var gate = http.RequestServices.GetRequiredService<IOperatorAgentGate>();
                var agent = await gate.OperatorAgentAsync(AgentWorkAccess.SubjectOf(http.User), http.RequestAborted);
                if (string.IsNullOrWhiteSpace(agent)) return OperatorAgentGateFilter.Refusal();

                OperatorAgentGateFilter.Remember(http, agent);
                return await next(invocation);
            })
            .WithTags("OperationAgent");
        ReadOperatorNode.MapEndpoint(routes);
        RequestIsolatedDiagnosis.MapEndpoint(routes);
        RequestRepositoryPreparation.MapEndpoint(routes);
        GetRepositoryPreparationProfile.MapEndpoint(routes);
        ProposeRepositoryPreparation.MapEndpoint(routes);
        ConfirmRepositoryPreparation.MapEndpoint(routes);
        ReadRepositoryPreparation.MapEndpoint(routes);
        GetRepositoryApplicationProfile.MapEndpoint(routes);
        ProposeRepositoryApplication.MapEndpoint(routes);
        ConfirmRepositoryApplication.MapEndpoint(routes);
        ReadRepositoryApplication.MapEndpoint(routes);
        RequestRepositoryApplication.MapEndpoint(routes);
        ListNodes.MapAgentEndpoint(agentGroup);
        RequestReading.MapAgentEndpoint(agentGroup);
        ProposeChange.MapAgentEndpoint(agentGroup);
        RequestChange.MapAgentEndpoint(agentGroup);

        // Household managers (web, signed in) open and close homes; the agent tool reads under the work token policy.
        var homes = routes.MapGroup("/api/families/{familyId:guid}/homes").RequireAuthorization().WithTags("Homes");
        ListHomes.MapEndpoint(homes);
        PreviewHomeAreas.MapEndpoint(homes);
        SaveSuggestedHomeRooms.MapEndpoint(homes);
        ReadHomeCamera.MapEndpoints(homes);
        OpenHome.MapEndpoint(homes);
        CloseHome.MapEndpoint(homes);
        ClassifyHomeEntity.MapEndpoint(homes);
        ClassifyHomeEntities.MapEndpoint(homes);
        RestrictHomeEntity.MapEndpoint(homes);
        ReadHome.MapAgentEndpoint(routes);
        ListAgentHomeEntities.MapAgentEndpoint(routes);
        InspectAgentHomeSetup.MapAgentEndpoint(routes);
        ProposeAgentHomeClassification.MapEndpoint(routes);
        ReviewHomeClassification.MapEndpoints(routes);
        OfferHomeAction.MapAgentEndpoint(routes);
        HomeActionOffers.MapEndpoints(routes);

        var options = routes.ServiceProvider.GetRequiredService<IOptions<OperationOptions>>().Value;
        if (options.NodeEndpoint.Enabled)
        {
            var nodeGroup = routes.MapGroup(string.Empty)
                .RequireHost($"*:{options.NodeEndpoint.Port}")
                .WithTags("OperationNode");
            Enrol.MapEndpoint(nodeGroup);
            ReportExecutionAvailability.MapEndpoint(nodeGroup);
            ReportRepositoryAvailability.MapEndpoint(nodeGroup);
            ReportApplicationAvailability.MapEndpoint(nodeGroup);
            ClaimRepositoryApplication.MapEndpoint(nodeGroup);
            StoreApplicationReceipt.MapEndpoint(nodeGroup);
            ReadExecutionRecovery.MapApplicationEndpoints(nodeGroup);
            ClaimRepositoryPreparation.MapEndpoint(nodeGroup);
            StorePreparationArtifact.MapEndpoint(nodeGroup);
            ReadExecutionRecovery.MapRepositoryEndpoints(nodeGroup);
            ClaimNodeExecution.MapEndpoint(nodeGroup);
            RenewNodeExecution.MapEndpoint(nodeGroup);
            ReportExecutionEvent.MapEndpoint(nodeGroup);
            StoreExecutionArtifact.MapEndpoint(nodeGroup);
            ConfirmExecutionStopped.MapEndpoint(nodeGroup);
            ReadExecutionRecovery.MapEndpoints(nodeGroup);
            CompleteExecutionModel.MapEndpoint(nodeGroup);
            ClaimRequests.MapEndpoint(nodeGroup);
            ReportResult.MapEndpoint(nodeGroup);
        }

        return routes;
    }

    /// <summary>Applies the module migrations and seeds the closed capability catalogue. Run after the core migrations; the seed is idempotent.</summary>
    public static async Task MigrateOperationAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OperationDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
        await CapabilitySeeder.SeedAsync(db, cancellationToken);
    }
}
