using DomusMind.Domain.Responsibilities.Events;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Integrations;
using DomusMind.Modules.Calendar.Integrations.Microsoft;
using DomusMind.Modules.Calendar.Integrations.Google;
using DomusMind.Modules.Calendar.Jobs;
using DomusMind.Modules.Calendar.Persistence;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Calendar;

public static class CalendarModule
{
    public static IServiceCollection AddCalendarHandlers(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IDomainEventHandler<ResponsibilityDomainArchived>, ForgetArchivedArea>();
        services.AddScoped<ICommandHandler<AddEventParticipant.Command, AddEventParticipantResponse>, AddEventParticipant.Handler>();
        services.AddScoped<ICommandHandler<AddReminder.Command, AddReminderResponse>, AddReminder.Handler>();
        services.AddScoped<ICommandHandler<AddTimelineNote.Command, TimelineNoteItem>, AddTimelineNote.Handler>();
        services.AddScoped<ICommandHandler<CancelEvent.Command, CancelEventResponse>, CancelEvent.Handler>();
        services.AddScoped<ICommandHandler<ConfigureExternalCalendarConnection.Command, ConfigureExternalCalendarConnectionResponse>, ConfigureExternalCalendarConnection.Handler>();
        services.AddScoped<ICommandHandler<ConnectExternalCalendarAccount.Command, ExternalCalendarConnectionDetailResponse>, ConnectExternalCalendarAccount.Handler>();
        services.AddScoped<ICommandHandler<CreateCalendarSubscription.Command, CreateCalendarSubscription.CreatedCalendarSubscription>, CreateCalendarSubscription.Handler>();
        services.AddScoped<IQueryHandler<DetectCalendarConflicts.Query, CalendarConflictsResponse>, DetectCalendarConflicts.Handler>();
        services.AddScoped<ICommandHandler<DisconnectExternalCalendarConnection.Command, bool>, DisconnectExternalCalendarConnection.Handler>();
        services.AddScoped<IQueryHandler<GetExternalCalendarConnectionDetail.Query, ExternalCalendarConnectionDetailResponse>, GetExternalCalendarConnectionDetail.Handler>();
        services.AddScoped<IQueryHandler<GetExternalCalendarEntry.Query, GetExternalCalendarEntryResponse>, GetExternalCalendarEntry.Handler>();
        services.AddScoped<IQueryHandler<GetFamilyPlans.Query, FamilyPlansResponse>, GetFamilyPlans.Handler>();
        services.AddScoped<IQueryHandler<GetFamilyTimeline.Query, FamilyTimelineResponse>, GetFamilyTimeline.Handler>();
        services.AddScoped<IQueryHandler<GetMemberAgenda.Query, MemberAgendaResponse>, GetMemberAgenda.Handler>();
        services.AddScoped<IQueryHandler<GetHouseholdCalendarConnectionStatuses.Query, IReadOnlyList<HouseholdCalendarConnectionStatusResponse>>, GetHouseholdCalendarConnectionStatuses.Handler>();
        services.AddScoped<IQueryHandler<GetMemberExternalCalendarConnections.Query, IReadOnlyCollection<ExternalCalendarConnectionSummaryResponse>>, GetMemberExternalCalendarConnections.Handler>();
        services.AddScoped<IQueryHandler<ListCalendarSubscriptions.Query, IReadOnlyCollection<CalendarSubscriptionSummary>>, ListCalendarSubscriptions.Handler>();
        services.AddScoped<IQueryHandler<ProposeAlternativeTimes.Query, ProposeAlternativeTimesResponse>, ProposeAlternativeTimes.Handler>();
        services.AddScoped<IQueryHandler<ReadCalendarSubscriptionFeed.Query, ReadCalendarSubscriptionFeed.CalendarSubscriptionFeed?>, ReadCalendarSubscriptionFeed.Handler>();
        services.AddScoped<ICommandHandler<RemoveEventParticipant.Command, RemoveEventParticipantResponse>, RemoveEventParticipant.Handler>();
        services.AddScoped<ICommandHandler<RemoveReminder.Command, RemoveReminderResponse>, RemoveReminder.Handler>();
        services.AddScoped<ICommandHandler<SetReminder.Command, PlanReminder>, SetReminder.Handler>();
        services.AddScoped<IQueryHandler<GetReminderTimes.Query, ReminderTimesResponse>, GetReminderTimes.Handler>();
        services.AddScoped<ICommandHandler<RescheduleEvent.Command, RescheduleEventResponse>, RescheduleEvent.Handler>();
        services.AddScoped<ICommandHandler<RevokeCalendarSubscription.Command, bool>, RevokeCalendarSubscription.Handler>();
        services.AddScoped<ICalendarSharing, CalendarSharing>();
        services.AddScoped<IQueryHandler<GetCalendarEntrySharing.Query, CalendarEntrySharingResponse>, GetCalendarEntrySharing.Handler>();
        services.AddScoped<ICommandHandler<SetCalendarFeedSharing.Command, bool>, SetCalendarFeedSharing.Handler>();
        services.AddScoped<ICommandHandler<SetCalendarEntrySharing.Command, bool>, SetCalendarEntrySharing.Handler>();
        services.AddScoped<ICommandHandler<ScheduleEvent.Command, ScheduleEventResponse>, ScheduleEvent.Handler>();
        services.AddScoped<ICommandHandler<StartOutlookAuthorization.Command, OutlookAuthorizationUrlResponse>, StartOutlookAuthorization.Handler>();
        services.AddScoped<IQueryHandler<SuggestEventParticipants.Query, SuggestEventParticipantsResponse>, SuggestEventParticipants.Handler>();
        services.AddScoped<ICommandHandler<SyncExternalCalendarConnection.Command, SyncExternalCalendarConnectionResponse>, SyncExternalCalendarConnection.Handler>();
        services.AddScoped<ICommandHandler<SyncMemberExternalCalendarConnections.Command, SyncMemberExternalCalendarConnectionsResponse>, SyncMemberExternalCalendarConnections.Handler>();
        services.AddCalendarPlanReader();
        services.AddScoped<ICalendarExternalEntryReader, CalendarExternalEntryReader>();
        services.AddScoped<IPlanReminderReader, PlanReminderReader>();
        services.AddScoped<ICalendarWriter, CalendarWriter>();
        services.AddScoped<ICalendarQueries, CalendarQueries>();
        services.AddScoped<IJobSource, AgendaJobSource>();
        services.AddScoped<ICalendarSubscriptionTokenGenerator, CalendarSubscriptionTokenGenerator>();

        // External calendar integrations
        services.AddOptions<MicrosoftGraphOptions>()
            .Bind(configuration.GetSection(MicrosoftGraphOptions.SectionName))
            .Validate(
                options => options.Validate() is null,
                "MicrosoftGraph requires both credentials, an allowed callback URI, and a Base64 encryption key containing exactly 32 bytes.")
            .ValidateOnStart();
        services.AddScoped<IExternalCalendarAuthService, MicrosoftGraphCalendarAuthService>();
        services.AddScoped<IExternalCalendarProviderClient, MicrosoftGraphCalendarClient>();
        services.AddOptions<GoogleCalendarOptions>()
            .Bind(configuration.GetSection(GoogleCalendarOptions.SectionName))
            .Validate(options => options.IsValid(), "GoogleCalendar requires both credentials and allowed callback URIs.")
            .ValidateOnStart();
        services.AddHttpClient<GoogleCalendarOAuthClient>()
            .RemoveAllLoggers()
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        services.AddHttpClient<GoogleCalendarSnapshotClient>()
            .RemoveAllLoggers()
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        services.AddScoped<GoogleCalendarAuthService>();
        services.AddScoped<ICommandHandler<StartGoogleCalendarAuthorization.Command, GoogleCalendarAuthorizationResponse>,
            StartGoogleCalendarAuthorization.Handler>();
        services.AddScoped<IExternalCalendarSyncLeaseService, ExternalCalendarConnectionLeaseService>();
        services.AddHttpClient("MicrosoftGraph")
            .ConfigureHttpClient(c => c.BaseAddress = new Uri("https://graph.microsoft.com/"));

        // Background worker
        services.Configure<ExternalCalendarRefreshOptions>(
            configuration.GetSection(ExternalCalendarRefreshOptions.SectionName));
        if (configuration.GetValue("BackgroundJobs:Enabled", true))
            services.AddHostedService<ExternalCalendarRefreshWorker>();
        return services;
    }

    public static IEndpointRouteBuilder MapCalendarEndpoints(this IEndpointRouteBuilder routes)
    {
        AddEventParticipant.MapEndpoint(routes);
        AddReminder.MapEndpoint(routes);
        AddTimelineNote.MapEndpoint(routes);
        CancelEvent.MapEndpoint(routes);
        ConfigureExternalCalendarConnection.MapEndpoint(routes);
        ConnectExternalCalendarAccount.MapEndpoint(routes);
        ConnectExternalCalendarAccount.MapGoogleEndpoint(routes);
        CreateCalendarSubscription.MapEndpoint(routes);
        DetectCalendarConflicts.MapEndpoint(routes);
        DisconnectExternalCalendarConnection.MapEndpoint(routes);
        GetExternalCalendarConnectionDetail.MapEndpoint(routes);
        GetExternalCalendarEntry.MapEndpoint(routes);
        GetFamilyPlans.MapEndpoint(routes);
        GetFamilyTimeline.MapEndpoint(routes);
        GetMemberAgenda.MapEndpoint(routes);
        GetMemberExternalCalendarConnections.MapEndpoint(routes);
        GetHouseholdCalendarConnectionStatuses.MapEndpoint(routes);
        ListCalendarSubscriptions.MapEndpoint(routes);
        ProposeAlternativeTimes.MapEndpoint(routes);
        ReadCalendarSubscriptionFeed.MapEndpoint(routes);
        RemoveEventParticipant.MapEndpoint(routes);
        RemoveReminder.MapEndpoint(routes);
        SetReminder.MapEndpoint(routes);
        GetReminderTimes.MapEndpoint(routes);
        RescheduleEvent.MapEndpoint(routes);
        RevokeCalendarSubscription.MapEndpoint(routes);
        ScheduleEvent.MapEndpoint(routes);
        StartOutlookAuthorization.MapEndpoint(routes);
        StartGoogleCalendarAuthorization.MapEndpoint(routes);
        SuggestEventParticipants.MapEndpoint(routes);
        SyncExternalCalendarConnection.MapEndpoint(routes);
        SyncMemberExternalCalendarConnections.MapEndpoint(routes);
        return routes;
    }

    /// <summary>Registers the projection reader without Calendar handlers or background jobs.</summary>
    public static IServiceCollection AddCalendarPlanReader(this IServiceCollection services) =>
        services.AddScoped<ICalendarPlanReader, CalendarPlanReader>();

    public static IServiceCollection AddCalendarPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("domusmind");
        services.AddDbContext<CalendarDbContext>(options => CalendarPersistence.Configure(options, connectionString));
        services.AddScoped<IEventLogCommitParticipant, CalendarEventCommitParticipant>();
        return services;
    }

    public static async Task MigrateCalendarAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CalendarDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }

    /// <summary>The Microsoft Graph options, read once at startup so a bad configuration fails fast.</summary>
    public static void ValidateIntegrationOptions(IServiceProvider services) =>
        _ = services.GetRequiredService<IOptions<MicrosoftGraphOptions>>().Value;
}
