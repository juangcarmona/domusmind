using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Agents.Gmail;
using DomusMind.Modules.ModelGateway.Contracts;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Modules.Platform.Requests;
using DomusMind.Modules.Platform.Triggers;
using DomusMind.Modules.Platform.Skills;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace DomusMind.Modules.Platform;

/// <summary>Composition entry point of the Platform module (ADR-0023): the only public entry point of the implementation assembly.</summary>
public static class PlatformModule
{
    public static async Task<IResult> ListPersonalAgentDraftsAsync(IQueryDispatcher queries, CancellationToken ct) =>
        (await queries.Dispatch(new PersonalAgentDrafts.List(), ct)).ToHttp(Results.Ok);

    public static async Task<IResult> CreatePersonalAgentDraftAsync(ICommandDispatcher commands,
        SavePersonalAgentDraft input, CancellationToken ct) =>
        (await commands.Dispatch(new PersonalAgentDrafts.Create(input), ct))
            .ToHttp(value => Results.Json(value, statusCode: StatusCodes.Status201Created));

    public static async Task<IResult> ChangePersonalAgentDraftAsync(ICommandDispatcher commands,
        Guid id, SavePersonalAgentDraft input, CancellationToken ct) =>
        (await commands.Dispatch(new PersonalAgentDrafts.Change(id, input), ct)).ToHttp(Results.Ok);

    public static async Task<IResult> RemovePersonalAgentDraftAsync(ICommandDispatcher commands,
        Guid id, Guid revision, CancellationToken ct) =>
        (await commands.Dispatch(new PersonalAgentDrafts.Remove(id, revision), ct)).ToHttp(_ => Results.NoContent());

    public static async Task<IResult> ListPersonalAgentChatOptionsAsync(IQueryDispatcher queries, CancellationToken ct) =>
        (await queries.Dispatch(new PersonalAgentChats.ListOptions(), ct)).ToHttp(Results.Ok);

    public static async Task<IResult> ReadPersonalAgentChatAsync(IQueryDispatcher queries, Guid id, CancellationToken ct) =>
        (await queries.Dispatch(new PersonalAgentChats.Read(id), ct)).ToHttp(Results.Ok);

    public static async Task<IResult> ConfirmPersonalAgentAsync(ICommandDispatcher commands, Guid id,
        ConfirmPersonalAgent body, CancellationToken ct) =>
        (await commands.Dispatch(new PersonalAgentChats.Confirm(id, body), ct)).ToHttp(_ => Results.NoContent());

    public static async Task<IResult> SendPersonalAgentMessageAsync(ICommandDispatcher commands, Guid id,
        NewPersonalAgentMessage body, CancellationToken ct) =>
        (await commands.Dispatch(new PersonalAgentChats.Send(id, body), ct))
            .ToHttp(accepted => Results.Accepted($"/api/agents/personal/{id}/chat", accepted));

    public static async Task<IResult> SetPersonalAgentAvailabilityAsync(ICommandDispatcher commands, Guid id,
        PersonalAgentAvailability body, CancellationToken ct) =>
        (await commands.Dispatch(new SetPersonalAgentAvailability.Command(id, body.Revision, body.Enabled), ct))
            .ToHttp(_ => Results.NoContent());

    /// <summary>Registers the DbContext (schema "platform"), the queue, the LISTEN connection and the reaper.</summary>
    public static IServiceCollection AddPlatformModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("domusmind");
        services.Configure<WorkQueueOptions>(configuration.GetSection(WorkQueueOptions.Section));
        services.Configure<AgentBudgetOptions>(configuration.GetSection(AgentBudgetOptions.Section));
        services.TryAddSingleton(TimeProvider.System);
        services.AddDbContext<PlatformDbContext>(options => PlatformPersistence.Configure(options, connectionString));
        services.AddScoped<WorkQueue>();
        services.AddScoped<DomusMind.Modules.Operation.Contracts.IRepositoryPreparationWork, RepositoryPreparationWorkAccess>();
        services.AddScoped<ICommandHandler<CancelRepositoryPreparation.Command, CallResult<bool>>, CancelRepositoryPreparation.Handler>();
        services.AddScoped<DomusMind.Modules.Operation.Contracts.IRepositoryOperatorProfile, RepositoryOperatorProfileAccess>();
        services.AddScoped<DomusMind.Modules.Operation.Contracts.IRepositoryApplicationProfile, ApplicationOperatorProfileAccess>();
        services.AddScoped<DomusMind.Modules.Operation.Contracts.IRepositoryApplicationWork, RepositoryApplicationWorkAccess>();
        services.AddScoped<ICommandHandler<CancelRepositoryApplication.Command, CallResult<bool>>, CancelRepositoryApplication.Handler>();
        services.AddScoped<IDomainEventHandler<DomusMind.Domain.Operation.Events.RepositoryApplicationConfirmed>, EnqueueRepositoryApplication>();
        services.AddScoped<DomusMind.Application.Abstractions.Persistence.IEventLogCommitParticipant, PreparationQueueCommitParticipant>();
        services.AddScoped<IDomainEventHandler<DomusMind.Domain.Operation.Events.RepositoryPreparationConfirmed>, EnqueueRepositoryPreparation>();
        services.AddSingleton<TelegramPlanningTurns>();
        services.AddScoped<TelegramPlanning>();
        services.AddScoped<ITelegramPlanningWork>(sp => sp.GetRequiredService<TelegramPlanning>());
        services.AddScoped<IKnowledgeIndexWork, KnowledgeIndexWork>();
        services.AddSingleton<WorkSignal>();
        services.AddSingleton(sp => ActivatorUtilities.CreateInstance<WorkListener>(sp, connectionString ?? string.Empty));
        services.AddSingleton<IHostedService>(sp => sp.GetRequiredService<WorkListener>());
        services.AddSingleton<WorkLongPoll>();
        services.AddHostedService<WorkReaper>();
        services.AddAgentApi(configuration);
        services.AddOptions<GmailOAuthOptions>().Bind(configuration.GetSection(GmailOAuthOptions.Section))
            .Validate(options => options.IsValid(), "Gmail requires both credentials and allowed callback URIs.")
            .ValidateOnStart();
        services.AddHttpClient<GmailOAuthClient>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(5);
            client.MaxResponseContentBufferSize = 64 * 1024;
        }).RemoveAllLoggers()
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        services.AddHttpClient<GmailReadClient>().RemoveAllLoggers()
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        services.AddScoped<GmailAgentAccess>();
        services.AddScoped<IQueryHandler<SearchAgentGmail.Query, CallResult<GmailSearchResponse>>, SearchAgentGmail.Handler>();
        services.AddScoped<IQueryHandler<ReadAgentGmailThread.Query, CallResult<GmailThreadEvidence>>, ReadAgentGmailThread.Handler>();
        services.AddScoped<GmailMailboxOwnership>();
        services.AddScoped<GmailMailboxConsent>();
        services.AddScoped<ICommandHandler<StartGmailConsent.Command, CallResult<GmailAuthorizationResponse>>, StartGmailConsent.Handler>();
        services.AddScoped<ICommandHandler<ConnectGmailMailbox.Command, CallResult<GmailMailboxResponse>>, ConnectGmailMailbox.Handler>();
        services.AddScoped<IQueryHandler<ListGmailMailboxes.Query, CallResult<GmailMailboxResponse[]>>, ListGmailMailboxes.Handler>();
        services.AddScoped<ICommandHandler<DisconnectGmailMailbox.Command, CallResult<bool>>, DisconnectGmailMailbox.Handler>();
        services.AddSkillGovernance(configuration);
        services.AddRequestHandlers();
        services.AddTriggers(configuration);
        return services;
    }

    /// <summary>Reads scoped shared Agenda evidence through the typed agent controller.</summary>
    public static Task<ShoppingReadToolResponse?> ReadShoppingForAgentAsync(
        IQueryDispatcher dispatcher, AgentPrincipal agent, CancellationToken ct) =>
        dispatcher.Dispatch(new ReadAgentShopping.Query(agent), ct);

    public static Task<AgendaReadToolResponse?> ReadAgendaForAgentAsync(
        IQueryDispatcher dispatcher, AgentPrincipal agent, string day, CancellationToken ct, bool mine = false) =>
        dispatcher.Dispatch(new ReadAgentAgenda.Query(agent, day, mine), ct);

    /// <summary>Maps the household request routes (signed-in members) and the agent API routes (agents host tokens only).</summary>
    public static IEndpointRouteBuilder MapPlatformEndpoints(this IEndpointRouteBuilder routes)
    {
        GetOperatorSuricata.MapEndpoint(routes);
        AskOperatorSuricata.MapEndpoint(routes);
        ReadOperatorSuricata.MapEndpoint(routes);
        CancelOperatorSuricata.MapEndpoint(routes);
        GetIsolatedSuricata.MapEndpoint(routes);
        AskIsolatedSuricata.MapEndpoint(routes);
        ReadIsolatedSuricata.MapEndpoint(routes);
        CancelIsolatedSuricata.MapEndpoint(routes);
        CancelRepositoryPreparation.MapEndpoint(routes);
        CancelRepositoryApplication.MapEndpoint(routes);
        CreateAgentRequest.MapEndpoint(routes);
        CancelWork.MapEndpoint(routes);
        GetAgentRequest.MapEndpoint(routes);
        ReadAgentConversations.MapEndpoints(routes);
        ChatActions.MapEndpoints(routes);
        FamilyAgentNames.MapEndpoint(routes);
        PreviewRecurringAssignment.MapEndpoint(routes);
        ExchangeAgentToken.MapEndpoint(routes);
        ClaimWork.MapEndpoint(routes);
        HeartbeatWork.MapEndpoint(routes);
        CompleteWork.MapEndpoint(routes);
        InvokeTelegramTool.MapEndpoint(routes);
        FailWork.MapEndpoint(routes);
        DelegateWork.MapEndpoint(routes);
        ReadChildResult.MapEndpoint(routes);
        SearchAgentGmail.MapEndpoint(routes);
        ReadAgentGmailThread.MapEndpoint(routes);
        StartGmailConsent.MapEndpoint(routes);
        ConnectGmailMailbox.MapEndpoint(routes);
        ListGmailMailboxes.MapEndpoint(routes);
        DisconnectGmailMailbox.MapEndpoint(routes);
        MapTriggerEndpoints(routes);
        ProposeSkillVersion.MapEndpoint(routes);
        ProposeOperatorSkillVersion.MapEndpoint(routes);
        GetSkillProposalStatus.MapEndpoint(routes);
        WriteOperatorNotice.MapEndpoint(routes);
        DecideSkillVersion.MapEndpoint(routes);
        RollbackSkillVersion.MapEndpoint(routes);
        SetAutoActivation.MapEndpoint(routes);
        GetSkillAutoActivationPermission.MapEndpoint(routes);
        ListOperatorNotices.MapEndpoint(routes);
        GetSkillVersionReview.MapEndpoint(routes);
        return routes;
    }

    public static Task<IReadOnlyList<FamilyAgentModel>?> GetFamilyAgentsAsync(IQueryDispatcher queries, CancellationToken cancellationToken) =>
        queries.Dispatch(new GetFamilyAgentsQuery(), cancellationToken);

    private static void MapTriggerEndpoints(IEndpointRouteBuilder routes)
    {
        var group = routes.MapTriggerRoutes();
        PreviewTrigger.MapEndpoint(group);
        CreateTrigger.MapEndpoint(group);
        ListTriggers.MapEndpoint(group);
        ChangeTrigger.MapEndpoint(group);
        SetTriggerGrants.MapEndpoint(group);
        EnableTrigger.MapEndpoint(group);
        PauseTrigger.MapEndpoint(group);
        ResumeTrigger.MapEndpoint(group);
        RemoveTrigger.MapEndpoint(group);
        RunTriggerOnce.MapEndpoint(group);
        ListOccurrences.MapEndpoint(group);
        RetryOccurrence.MapEndpoint(group);
        TransferTriggerOwner.MapEndpoint(group);
        RollbackTriggerOwner.MapEndpoint(group);
        PublishOccurrence.MapEndpoint(group);
    }

    private static void AddTriggers(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IRecurringAgendaAssignments, RecurringAgendaAssignments>();
        services.AddScoped<AgendaAssignmentRuns>();
        services.Configure<TriggerOptions>(configuration.GetSection(TriggerOptions.Section));
        services.AddOptions<AuthorizationOptions>().Configure<IPlatformOperators>(PlatformPolicies.Configure);
        services.AddScoped<ITriggerCallers, TriggerCallers>();
        services.AddScoped<IQueryHandler<PreviewTrigger.Query, CallResult<PreviewResponse>>, PreviewTrigger.Handler>();
        services.AddScoped<IValidator<PreviewTrigger.Query>, PreviewTrigger.Validator>();
        services.AddScoped<ICommandHandler<CreateTrigger.Command, CallResult<TriggerView>>, CreateTrigger.Handler>();
        services.AddScoped<IValidator<CreateTrigger.Command>, CreateTrigger.Validator>();
        services.AddScoped<IQueryHandler<ListTriggers.Query, CallResult<IReadOnlyList<TriggerView>>>, ListTriggers.Handler>();
        services.AddScoped<ICommandHandler<ChangeTrigger.Command, CallResult<bool>>, ChangeTrigger.Handler>();
        services.AddScoped<IValidator<ChangeTrigger.Command>, ChangeTrigger.Validator>();
        services.AddScoped<ICommandHandler<SetTriggerGrants.Command, CallResult<bool>>, SetTriggerGrants.Handler>();
        services.AddScoped<ICommandHandler<EnableTrigger.Command, CallResult<bool>>, EnableTrigger.Handler>();
        services.AddScoped<ICommandHandler<PauseTrigger.Command, CallResult<bool>>, PauseTrigger.Handler>();
        services.AddScoped<ICommandHandler<ResumeTrigger.Command, CallResult<bool>>, ResumeTrigger.Handler>();
        services.AddScoped<ICommandHandler<RemoveTrigger.Command, CallResult<bool>>, RemoveTrigger.Handler>();
        services.AddScoped<ICommandHandler<RunTriggerOnce.Command, CallResult<StartedOccurrence>>, RunTriggerOnce.Handler>();
        services.AddScoped<IQueryHandler<ListOccurrences.Query, CallResult<IReadOnlyList<OccurrenceView>>>, ListOccurrences.Handler>();
        services.AddScoped<ICommandHandler<RetryOccurrence.Command, CallResult<StartedOccurrence>>, RetryOccurrence.Handler>();
        services.AddScoped<ICommandHandler<TransferTriggerOwner.Command, CallResult<bool>>, TransferTriggerOwner.Handler>();
        services.AddScoped<ICommandHandler<RollbackTriggerOwner.Command, CallResult<bool>>, RollbackTriggerOwner.Handler>();
        services.AddScoped<ICommandHandler<PublishOccurrence.Command, CallResult<PublicationResult>>, PublishOccurrence.Handler>();
        services.TryAddScoped<IPublicationSink, ChannelPublicationSink>();
        services.AddScoped<IPublicationChannel, ChatsPublicationChannel>();
        services.AddScoped<OccurrenceScanner>();
        services.AddScoped<OccurrenceRunner>();
        services.AddScoped<OccurrenceCompletion>();
        services.AddScoped<MissedTriggerNotices>();
        services.AddScoped<TriggerEngine>();
        services.AddHostedService<TriggerScheduler>();
    }

    private static void AddAgentApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<AgentHostOptions>(configuration.GetSection(AgentHostOptions.Section));
        services.TryAddSingleton<AgentTokens>();
        services.AddAuthentication()
            .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, AgentHostAuthenticationHandler>(AgentHostAuth.Scheme, _ => { });
        services.Configure<AuthorizationOptions>(AgentHostAuth.ConfigurePolicies);
        services.AddScoped<IQueryHandler<ReadAgentShopping.Query, ShoppingReadToolResponse?>, ReadAgentShopping.Handler>();
        services.AddScoped<IQueryHandler<ReadAgentAgenda.Query, AgendaReadToolResponse?>, ReadAgentAgenda.Handler>();
        services.AddScoped<IQueryHandler<GetFamilyAgentsQuery, IReadOnlyList<FamilyAgentModel>?>, GetFamilyAgents>();
        services.AddScoped<IQueryHandler<PreviewRecurringAssignment.Query, CallResult<RecurringAssignmentPreview>>, PreviewRecurringAssignment.Handler>();
        services.AddScoped<FamilyAgentNames>();
        services.AddScoped<IFamilyAgentNames>(sp => sp.GetRequiredService<FamilyAgentNames>());
        services.AddScoped<ICommandHandler<FamilyAgentNames.Rename, CallResult<bool>>, FamilyAgentNames.Handler>();
        PersonalAgentDrafts.AddHandlers(services);
        PersonalAgentChats.AddHandlers(services);
        services.AddAuthorizationBuilder().AddPolicy("PlatformOperator", policy =>
            policy.RequireAuthenticatedUser().AddRequirements(new OperatorNodeRequirement()));
        services.AddScoped<IAuthorizationHandler, OperatorNodePolicy>();
        services.Configure<OperatorNodeOptions>(configuration.GetSection(OperatorNodeOptions.Section));
        services.AddScoped<OperatorNodeAdmission>();
        services.AddScoped<IQueryHandler<GetOperatorSuricata.Query, CallResult<OperatorSuricataProfile>>, GetOperatorSuricata.Handler>();
        services.AddScoped<ICommandHandler<AskOperatorSuricata.Command, CallResult<OperatorQuestionAccepted>>, AskOperatorSuricata.Handler>();
        services.AddScoped<IQueryHandler<ReadOperatorSuricata.Query, CallResult<OperatorQuestionView>>, ReadOperatorSuricata.Handler>();
        services.AddScoped<ICommandHandler<CancelOperatorSuricata.Command, CallResult<bool>>, CancelOperatorSuricata.Handler>();
        services.AddScoped<IQueryHandler<GetIsolatedSuricata.Query, CallResult<OperatorSuricataProfile>>, GetIsolatedSuricata.Handler>();
        services.AddScoped<ICommandHandler<AskIsolatedSuricata.Command, CallResult<OperatorQuestionAccepted>>, AskIsolatedSuricata.Handler>();
        services.AddScoped<IQueryHandler<ReadIsolatedSuricata.Query, CallResult<OperatorIsolatedQuestionView>>, ReadIsolatedSuricata.Handler>();
        services.AddScoped<ICommandHandler<CancelIsolatedSuricata.Command, CallResult<bool>>, CancelIsolatedSuricata.Handler>();
        services.AddScoped<PersonalAgentWorkAdmission>();
        services.AddScoped<PersonalAgentRetirement>();
        services.AddHostedService<PersonalAgentRetirementReconciliation>();
        services.AddScoped<ICommandHandler<SetHouseholdAgentAvailability.Command, CallResult<bool>>, SetHouseholdAgentAvailability.Handler>();
        services.AddScoped<ICommandHandler<SetPersonalAgentAvailability.Command, CallResult<bool>>, SetPersonalAgentAvailability.Handler>();
        services.AddScoped<IWorkLeases, WorkLeases>();
        services.AddScoped<WorkRequesters>();
        services.AddScoped<IWorkRequesters>(sp => sp.GetRequiredService<WorkRequesters>());
        services.AddScoped<IPrivateAgentRequests>(sp => sp.GetRequiredService<WorkRequesters>());
        services.AddScoped<IRememberedFactWork, RememberedFactWork>();
        services.AddScoped<IWorkModelCalls, WorkModelCalls>();
        services.AddScoped<IAgentGrants, RequestGrants>();
        services.AddScoped<IAgentAuthority, AgentAuthority>();
        services.AddScoped<IHouseholdProposalAdmission, HouseholdProposalAdmission>();
        services.AddScoped<IHomeClassificationWork, HomeClassificationWork>();
        services.TryAddScoped<IModelAnswers, NoModelAnswers>();
        services.AddScoped<ICommandHandler<ExchangeAgentToken.Command, CallResult<AgentTokenResponse>>, ExchangeAgentToken.Handler>();
        services.AddScoped<ICommandHandler<ClaimWork.Command, CallResult<ClaimWorkResponse?>>, ClaimWork.Handler>();
        services.AddScoped<ICommandHandler<HeartbeatWork.Command, CallResult<HeartbeatResponse>>, HeartbeatWork.Handler>();
        services.AddScoped<ICommandHandler<CompleteWork.Command, CallResult<bool>>, CompleteWork.Handler>();
        services.AddScoped<IValidator<CompleteWork.Command>, CompleteWork.Validator>();
        services.AddScoped<ICommandHandler<InvokeTelegramTool.Command, CallResult<TelegramToolResponse>>, InvokeTelegramTool.Handler>();
        services.AddScoped<ICommandHandler<DelegateWork.Command, CallResult<DelegatedWorkResponse>>, DelegateWork.Handler>();
        services.AddScoped<IValidator<DelegateWork.Command>, DelegateWork.Validator>();
        services.AddScoped<IQueryHandler<ReadChildResult.Query, CallResult<ChildResultResponse>>, ReadChildResult.Handler>();
        services.AddScoped<ICommandHandler<FailWork.Command, CallResult<bool>>, FailWork.Handler>();
        services.AddScoped<IValidator<FailWork.Command>, FailWork.Validator>();
    }

    private static void AddSkillGovernance(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<PlatformOperatorOptions>(configuration.GetSection(PlatformOperatorOptions.Section));
        services.TryAddSingleton<IPlatformOperators, ConfiguredPlatformOperators>();
        services.Configure<SkillAutoActivationOptions>(configuration.GetSection(SkillAutoActivationOptions.Section));
        services.AddScoped<PlatformSettings>();
        services.AddScoped<OperatorNotices>();
        services.AddScoped<ICommandHandler<ProposeOperatorSkillVersion.Submit, CallResult<ProposedSkillResponse>>, ProposeOperatorSkillVersion.SubmitHandler>();
        services.AddScoped<IValidator<ProposeOperatorSkillVersion.Submit>, ProposeOperatorSkillVersion.Validator>();
        services.AddScoped<IQueryHandler<GetSkillProposalStatus.Query, CallResult<GetSkillProposalStatus.ProposalStatus>>, GetSkillProposalStatus.Handler>();
        services.AddScoped<ICommandHandler<ProposeSkillVersion.Command, CallResult<ProposedSkillResponse>>, ProposeSkillVersion.Handler>();
        services.AddScoped<IValidator<ProposeSkillVersion.Command>, ProposeSkillVersion.Validator>();
        services.AddScoped<ICommandHandler<WriteOperatorNotice.Command, CallResult<bool>>, WriteOperatorNotice.Handler>();
        services.AddScoped<IValidator<WriteOperatorNotice.Command>, WriteOperatorNotice.Validator>();
        services.AddScoped<ICommandHandler<DecideSkillVersion.Command, CallResult<ProposedSkillResponse>>, DecideSkillVersion.Handler>();
        services.AddScoped<IValidator<DecideSkillVersion.Command>, DecideSkillVersion.Validator>();
        services.AddScoped<ICommandHandler<RollbackSkillVersion.Command, CallResult<ProposedSkillResponse>>, RollbackSkillVersion.Handler>();
        services.AddScoped<ICommandHandler<RollbackSkillVersion.Preview, CallResult<ProposedSkillResponse>>, RollbackSkillVersion.Handler>();
        services.AddScoped<IValidator<RollbackSkillVersion.Command>, RollbackSkillVersion.Validator>();
        services.AddScoped<ICommandHandler<SetAutoActivation.Command, CallResult<bool>>, SetAutoActivation.Handler>();
        services.AddScoped<IQueryHandler<GetSkillAutoActivationPermission.Query, CallResult<SkillAutoActivationPermission>>,
            GetSkillAutoActivationPermission.Handler>();
        services.AddScoped<IQueryHandler<ListOperatorNotices.Query, CallResult<IReadOnlyList<OperatorNoticeResponse>>>, ListOperatorNotices.Handler>();
        services.AddScoped<IQueryHandler<GetSkillVersionReview.Query, CallResult<SkillVersionReviewResponse>>, GetSkillVersionReview.Handler>();
    }

    private static void AddRequestHandlers(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<CreateAgentRequest.Command, CallResult<AcceptedAgentRequest>>, CreateAgentRequest.Handler>();
        services.AddScoped<IValidator<CreateAgentRequest.Command>, CreateAgentRequest.Validator>();
        services.AddScoped<ICommandHandler<CancelWork.Command, CallResult<bool>>, CancelWork.Handler>();
        services.AddScoped<IQueryHandler<GetAgentRequest.Query, CallResult<AgentRequestResponse>>, GetAgentRequest.Handler>();
        services.AddScoped<IQueryHandler<ChildChatDisclosure.Query, CallResult<ChildChatDisclosure.Disclosure>>, ChildChatDisclosure.Handler>();
        services.AddScoped<AgentDocumentEvidence>();
        services.AddScoped<ChatActions>();
        services.AddScoped<ChatPlans>();
        services.AddScoped<ICommandHandler<ChatActions.Decision, CallResult<AgentRequestResponse>>, ChatActions.DecisionHandler>();
        services.AddScoped<IQueryHandler<ReadAgentConversations.List, CallResult<IReadOnlyList<AgentConversationSummary>>>, ReadAgentConversations.Handler>();
        services.AddScoped<IQueryHandler<ReadAgentConversations.Detail, CallResult<AgentConversation>>, ReadAgentConversations.Handler>();
    }

    /// <summary>Applies the module migrations. Run after the core and Languages migrations.</summary>
    public static async Task MigratePlatformAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }
}
