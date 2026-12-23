using DomusMind.Application.Features.HouseholdAssets;
using DomusMind.Contracts.HouseholdAssets;
﻿using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Features.Auth.ChangePassword;
using DomusMind.Application.Features.Auth.GetCurrentUser;
using DomusMind.Application.Features.Auth.Login;
using DomusMind.Application.Features.Auth.Logout;
using DomusMind.Application.Features.Auth.RefreshToken;
using DomusMind.Application.Features.Calendar.AddEventParticipant;
using DomusMind.Application.Features.Calendar.AddReminder;
using DomusMind.Application.Features.Calendar.AddTimelineNote;
using DomusMind.Application.Features.Calendar.CalendarSubscriptions;
using DomusMind.Application.Features.Calendar.CancelEvent;
using DomusMind.Application.Features.Calendar.ConfigureExternalCalendarConnection;
using DomusMind.Application.Features.Calendar.ConnectOutlookAccount;
using DomusMind.Application.Features.Calendar.DetectCalendarConflicts;
using DomusMind.Application.Features.Calendar.DisconnectExternalCalendarConnection;
using DomusMind.Application.Features.Calendar.GetExternalCalendarConnectionDetail;
using DomusMind.Application.Features.Calendar.GetFamilyPlans;
using DomusMind.Application.Features.Calendar.GetFamilyTimeline;
using DomusMind.Application.Features.Calendar.GetMemberAgenda;
using DomusMind.Application.Features.Calendar.GetMemberExternalCalendarConnections;
using DomusMind.Application.Features.Calendar.GetExternalCalendarEntry;
using DomusMind.Application.Features.Calendar.ProposeAlternativeTimes;
using DomusMind.Application.Features.Calendar.RemoveEventParticipant;
using DomusMind.Application.Features.Calendar.RemoveReminder;
using DomusMind.Application.Features.Calendar.RescheduleEvent;
using DomusMind.Application.Features.Calendar.ScheduleEvent;
using DomusMind.Application.Features.Calendar.SuggestEventParticipants;
using DomusMind.Application.Features.Calendar.SyncExternalCalendarConnection;
using DomusMind.Application.Features.Calendar.SyncMemberExternalCalendarConnections;
using DomusMind.Application.Features.Calendar.StartOutlookAuthorization;
using DomusMind.Application.Features.Family.AddMember;
using DomusMind.Application.Features.Family.CompleteOnboarding;
using DomusMind.Application.Features.Family.CreateFamily;
using DomusMind.Application.Features.Family.ConfirmFamilyTimeZone;
using DomusMind.Application.Features.Family.UpdateFamilySettings;
using DomusMind.Application.Features.Family.GetEnrichedTimeline;
using DomusMind.Application.Features.Family.GetFamily;
using DomusMind.Application.Features.Family.GetWeeklyGrid;
using DomusMind.Application.Features.Family.GetFamilyMembers;
using DomusMind.Application.Features.Family.GetHouseholdTimeline;
using DomusMind.Application.Features.Family.GetMemberActivity;
using DomusMind.Application.Features.Family.GetMemberDetails;
using DomusMind.Application.Features.Family.GetMyFamily;
using DomusMind.Application.Features.Family.InviteMember;
using DomusMind.Application.Features.Family.LinkMemberAccount;
using DomusMind.Application.Features.Family.UpdateMember;
using DomusMind.Application.Features.Family.UpdateMemberProfile;
using DomusMind.Application.Features.Family.DisableMemberAccess;
using DomusMind.Application.Features.Family.EnableMemberAccess;
using DomusMind.Application.Features.Family.ProvisionMemberAccess;
using DomusMind.Application.Features.Family.RegenerateTemporaryPassword;
using DomusMind.Application.Features.Languages.GetSupportedLanguages;
using DomusMind.Application.Features.Setup.GetSetupStatus;
using DomusMind.Application.Features.Setup.InitializeSystem;
using DomusMind.Application.Features.Responsibilities.AssignPrimaryOwner;
using DomusMind.Application.Features.Responsibilities.AssignSecondaryOwner;
using DomusMind.Application.Features.Responsibilities.ArchiveResponsibilityDomain;
using DomusMind.Application.Features.Responsibilities.CreateResponsibilityDomain;
using DomusMind.Application.Features.Responsibilities.DetectResponsibilityOverload;
using DomusMind.Application.Features.Responsibilities.GetHouseholdAreas;
using DomusMind.Application.Features.Responsibilities.GetResponsibilityBalance;
using DomusMind.Application.Features.Responsibilities.GetResponsibilityVisibility;
using DomusMind.Application.Features.Responsibilities.RemoveSecondaryOwner;
using DomusMind.Application.Features.Responsibilities.RenameResponsibilityDomain;
using DomusMind.Application.Features.Responsibilities.SuggestResponsibilityOwner;
using DomusMind.Application.Features.Responsibilities.TransferResponsibility;
using DomusMind.Application.Features.Responsibilities.UpdateResponsibilityDomainColor;
using DomusMind.Application.Features.Tasks.AssignTask;
using DomusMind.Application.Features.Tasks.CancelTask;
using DomusMind.Application.Features.Tasks.CompleteTask;
using DomusMind.Application.Features.Tasks.CreateRoutine;
using DomusMind.Application.Features.Tasks.DeleteRoutine;
using DomusMind.Application.Features.Tasks.CreateTask;
using DomusMind.Application.Features.Tasks.GetRoutinesByFamily;
using DomusMind.Application.Features.Tasks.PauseRoutine;
using DomusMind.Application.Features.Tasks.ReassignTask;
using DomusMind.Application.Features.Tasks.UnassignTask;
using DomusMind.Application.Features.Tasks.RescheduleTask;
using DomusMind.Application.Features.Tasks.ResumeRoutine;
using DomusMind.Application.Features.Tasks.UpdateRoutine;
using DomusMind.Application.Features.Lists.CreateList;
using DomusMind.Application.Features.Lists.AddItemToList;
using DomusMind.Application.Features.Lists.ToggleListItem;
using DomusMind.Application.Features.Lists.GetFamilyLists;
using DomusMind.Application.Features.Lists.GetListDetail;
using DomusMind.Application.Features.Lists.UpdateListItem;
using DomusMind.Application.Features.Lists.RemoveListItem;
using DomusMind.Application.Features.Lists.LinkList;
using DomusMind.Application.Features.Lists.UnlinkList;
using DomusMind.Application.Features.Lists.CreateLinkedListForEvent;
using DomusMind.Application.Features.Lists.CreateShoppingListFromMealPlan;
using DomusMind.Application.Features.Lists.GetListByLinkedEntity;
using DomusMind.Application.Features.Lists.RenameList;
using DomusMind.Application.Features.Lists.DeleteList;
using DomusMind.Application.Features.Lists.ReorderListItems;
using DomusMind.Application.Features.Lists.SetItemImportance;
using DomusMind.Application.Features.Lists.SetItemTemporal;
using DomusMind.Application.Features.Lists.ClearItemTemporal;
using DomusMind.Application.Features.Lists.SetItemContext;
using DomusMind.Application.Features.Lists.UpdateList;
using DomusMind.Application.Features.Lists.ArchiveList;
using DomusMind.Application.Features.Lists.RestoreList;
using DomusMind.Application.Features.MealPlanning.ApplyWeeklyTemplate;
using DomusMind.Application.Features.MealPlanning.CopyMealPlanFromPreviousWeek;
using DomusMind.Application.Features.MealPlanning.CreateMealPlan;
using DomusMind.Application.Features.MealPlanning.CreateRecipe;
using DomusMind.Application.Features.MealPlanning.CreateWeeklyTemplate;
using DomusMind.Application.Features.MealPlanning.GetFamilyRecipes;
using DomusMind.Application.Features.MealPlanning.GetMealPlan;
using DomusMind.Application.Features.MealPlanning.GetMealPlansForAgenda;
using DomusMind.Application.Features.MealPlanning.RequestShoppingList;
using DomusMind.Application.Features.MealPlanning.UpdateMealSlot;
using DomusMind.Application.Features.MealPlanning.AddRecipeIngredient;
using DomusMind.Application.Features.MealPlanning.DeleteRecipe;
using DomusMind.Application.Features.MealPlanning.GetRecipeDetail;
using DomusMind.Application.Features.MealPlanning.RemoveRecipeIngredient;
using DomusMind.Application.Features.MealPlanning.UpdateRecipe;
using DomusMind.Application.Features.MealPlanning.UpdateRecipeIngredient;
using DomusMind.Contracts.MealPlanning;
using DomusMind.Contracts.Auth;
using DomusMind.Contracts.Calendar;
using DomusMind.Contracts.Family;
using DomusMind.Contracts.Languages;
using DomusMind.Contracts.Responsibilities;
using DomusMind.Contracts.Setup;
using DomusMind.Contracts.Tasks;
using DomusMind.Contracts.Lists;
using DomusMind.Application.Features.Inbox.Capture;
using DomusMind.Application.Features.Inbox;
using DomusMind.Application.Features.Inbox.Get;
using DomusMind.Application.Features.Inbox.Interpret;
using DomusMind.Application.Features.Inbox.Decide;
using DomusMind.Application.Features.Inbox.Execute;
using DomusMind.Contracts.Inbox;
using DomusMind.Application.Features.Chats.CreateChatThread;
using DomusMind.Application.Features.Chats.GetChatThreads;
using DomusMind.Application.Features.Chats.GetChatMessages;
using DomusMind.Application.Features.Chats.PostChatMessage;
using DomusMind.Application.Features.Chats.AnswerAssistant;
using DomusMind.Application.Features.Chats.Assistant;
using DomusMind.Application.Features.Chats.ConfigureAssistantProviders;
using DomusMind.Application.Features.Inbox.FromAssistant;
using DomusMind.Domain.Chats.Events;
using DomusMind.Contracts.Chats;
using DomusMind.Domain.MealPlanning.Events;
using DomusMind.Domain.Inbox.Events;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Application.DependencyInjection;

public static class ApplicationServices
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services)
    {
        Features.Chats.Telegram.TelegramApplicationRegistration.AddTelegramApplication(services);
        Features.Documents.DocumentsApplicationRegistration.AddDocumentsApplication(services);
        services.AddScoped<ICommandHandler<CaptureInboxItemCommand, InboxItemModel>, CaptureInboxItemHandler>();
        services.AddScoped<IQueryHandler<GetInboxItemsQuery, IReadOnlyList<InboxItemModel>>, GetInboxItemsHandler>();
        services.AddScoped<IQueryHandler<GetInboxItemQuery, InboxItemModel?>, GetInboxItemHandler>();
        services.AddScoped<ICommandHandler<InterpretInboxItemCommand, InboxItemModel>, InterpretInboxItemHandler>();
        services.AddScoped<IInboxInterpreter, InboxInterpreterRouter>();
        services.AddScoped<ICommandHandler<RefineInboxProposalCommand, InboxItemModel>, DecideInboxProposalHandler>();
        services.AddScoped<ICommandHandler<RejectInboxProposalCommand, InboxItemModel>, DecideInboxProposalHandler>();
        services.AddScoped<ICommandHandler<MarkInboxProposalAppliedCommand, InboxItemModel>, DecideInboxProposalHandler>();
        services.AddScoped<ICommandHandler<AddTimelineNoteCommand, TimelineNoteItem>, AddTimelineNoteCommandHandler>();
        services.AddScoped<ICommandHandler<ApproveInboxProposalCommand, InboxItemModel>, ApproveInboxProposalHandler>();
        services.AddScoped<IDomainEventHandler<InboxProposalApproved>, ExecuteApprovedInboxProposalHandler>();
        services.AddScoped<IDomainEventHandler<AssistantProposalRequested>, StageAssistantProposalHandler>();
        services.AddScoped<ICommandHandler<CreateChatThreadCommand, ChatThreadModel>, CreateChatThreadHandler>();
        services.AddScoped<IQueryHandler<GetChatThreadsQuery, IReadOnlyList<ChatThreadModel>>, GetChatThreadsHandler>();
        services.AddScoped<IQueryHandler<GetChatMessagesQuery, IReadOnlyList<ChatMessageModel>>, GetChatMessagesHandler>();
        services.AddScoped<ICommandHandler<PostChatMessageCommand, PostChatMessageResult>, PostChatMessageHandler>();
        services.AddScoped<ICommandHandler<AnswerAssistantQuestionCommand, ChatMessageModel>, AnswerAssistantQuestionHandler>();
        services.AddScoped<IQueryHandler<GetAssistantProviderRouteQuery, AssistantProviderRouteResponse>, GetAssistantProviderRouteHandler>();
        services.AddScoped<ICommandHandler<ReplaceAssistantProviderRouteCommand, AssistantProviderRouteResponse>, ReplaceAssistantProviderRouteHandler>();
        services.AddScoped<IChatAssistant, AssistantProviderRouter>();
        services.AddScoped<IAssistantIntentClassifier, AssistantIntentClassifier>();
        services.AddScoped<IAssistantToolRouter, AssistantToolRouter>();
        // Auth slices
        services.AddScoped<ICommandHandler<LoginCommand, LoginResponse>, LoginCommandHandler>();
        services.AddScoped<ICommandHandler<RefreshTokenCommand, RefreshTokenResponse>, RefreshTokenCommandHandler>();
        services.AddScoped<ICommandHandler<ChangePasswordCommand, ChangePasswordResponse>, ChangePasswordCommandHandler>();
        services.AddScoped<ICommandHandler<LogoutCommand, LogoutResponse>, LogoutCommandHandler>();
        services.AddScoped<IQueryHandler<GetCurrentUserQuery, MeResponse>, GetCurrentUserQueryHandler>();

        // Family slices
        services.AddScoped<ICommandHandler<CreateFamilyCommand, CreateFamilyResponse>, CreateFamilyCommandHandler>();
        services.AddScoped<ICommandHandler<AddMemberCommand, AddMemberResponse>, AddMemberCommandHandler>();
        services.AddScoped<ICommandHandler<CompleteOnboardingCommand, CompleteOnboardingResponse>, CompleteOnboardingCommandHandler>();
        services.AddScoped<ICommandHandler<ConfirmFamilyTimeZoneCommand, ConfirmFamilyTimeZoneResponse>, ConfirmFamilyTimeZoneHandler>();
        services.AddScoped<ICommandHandler<UpdateFamilySettingsCommand, UpdateFamilySettingsResponse>, UpdateFamilySettingsCommandHandler>();
        services.AddScoped<ICommandHandler<InviteMemberCommand, InviteMemberResponse>, InviteMemberCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateMemberCommand, UpdateMemberResponse>, UpdateMemberCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateMemberProfileCommand, UpdateMemberProfileResponse>, UpdateMemberProfileCommandHandler>();
        services.AddScoped<ICommandHandler<LinkMemberAccountCommand, LinkMemberAccountResponse>, LinkMemberAccountCommandHandler>();
        services.AddScoped<ICommandHandler<ManageAccessInvitationCommand, DomusMind.Application.Abstractions.Security.AccessInvitation?>, ManageAccessInvitationCommandHandler>();
        services.AddScoped<ICommandHandler<ProvisionMemberAccessCommand, ProvisionMemberAccessResponse>, ProvisionMemberAccessCommandHandler>();
        services.AddScoped<ICommandHandler<RegenerateTemporaryPasswordCommand, RegenerateTemporaryPasswordResponse>, RegenerateTemporaryPasswordCommandHandler>();
        services.AddScoped<ICommandHandler<DisableMemberAccessCommand, DisableMemberAccessResponse>, DisableMemberAccessCommandHandler>();
        services.AddScoped<ICommandHandler<EnableMemberAccessCommand, EnableMemberAccessResponse>, EnableMemberAccessCommandHandler>();
        services.AddScoped<IQueryHandler<GetFamilyQuery, FamilyResponse>, GetFamilyQueryHandler>();
        services.AddScoped<IQueryHandler<GetMyFamilyQuery, FamilyResponse>, GetMyFamilyQueryHandler>();
        services.AddScoped<IQueryHandler<GetFamilyMembersQuery, IReadOnlyCollection<MemberDirectoryItemResponse>>, GetFamilyMembersQueryHandler>();
        services.AddScoped<IQueryHandler<GetMemberDetailsQuery, MemberDetailResponse>, GetMemberDetailsQueryHandler>();
        services.AddScoped<IQueryHandler<GetHouseholdTimelineQuery, HouseholdTimelineResponse>, GetHouseholdTimelineQueryHandler>();

        // Responsibilities slices
        services.AddScoped<ICommandHandler<CreateResponsibilityDomainCommand, CreateResponsibilityDomainResponse>, CreateResponsibilityDomainCommandHandler>();
        services.AddScoped<ICommandHandler<AssignPrimaryOwnerCommand, AssignPrimaryOwnerResponse>, AssignPrimaryOwnerCommandHandler>();
        services.AddScoped<ICommandHandler<AssignSecondaryOwnerCommand, AssignSecondaryOwnerResponse>, AssignSecondaryOwnerCommandHandler>();
        services.AddScoped<ICommandHandler<RemoveSecondaryOwnerCommand, RemoveSecondaryOwnerResponse>, RemoveSecondaryOwnerCommandHandler>();
        services.AddScoped<ICommandHandler<TransferResponsibilityCommand, TransferResponsibilityResponse>, TransferResponsibilityCommandHandler>();
        services.AddScoped<ICommandHandler<RenameResponsibilityDomainCommand, RenameResponsibilityDomainResponse>, RenameResponsibilityDomainCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateResponsibilityDomainColorCommand, UpdateResponsibilityDomainColorResponse>, UpdateResponsibilityDomainColorCommandHandler>();

        // Calendar slices
        services.AddScoped<ICommandHandler<CreateCalendarSubscriptionCommand, CreatedCalendarSubscription>, CreateCalendarSubscriptionCommandHandler>();
        services.AddScoped<ICommandHandler<RevokeCalendarSubscriptionCommand, bool>, RevokeCalendarSubscriptionCommandHandler>();
        services.AddScoped<IQueryHandler<ListCalendarSubscriptionsQuery, IReadOnlyCollection<CalendarSubscriptionSummary>>, ListCalendarSubscriptionsQueryHandler>();
        services.AddScoped<IQueryHandler<ReadCalendarSubscriptionFeedQuery, CalendarSubscriptionFeed?>, ReadCalendarSubscriptionFeedQueryHandler>();
        services.AddScoped<ICommandHandler<CreateCalendarSubscriptionCommand, CreatedCalendarSubscription>, CreateCalendarSubscriptionCommandHandler>();
        services.AddScoped<ICommandHandler<RevokeCalendarSubscriptionCommand, bool>, RevokeCalendarSubscriptionCommandHandler>();
        services.AddScoped<IQueryHandler<ListCalendarSubscriptionsQuery, IReadOnlyCollection<CalendarSubscriptionSummary>>, ListCalendarSubscriptionsQueryHandler>();
        services.AddScoped<IQueryHandler<ReadCalendarSubscriptionFeedQuery, CalendarSubscriptionFeed?>, ReadCalendarSubscriptionFeedQueryHandler>();
        services.AddScoped<ICommandHandler<ScheduleEventCommand, ScheduleEventResponse>, ScheduleEventCommandHandler>();
        services.AddScoped<ICommandHandler<RescheduleEventCommand, RescheduleEventResponse>, RescheduleEventCommandHandler>();
        services.AddScoped<ICommandHandler<CancelEventCommand, CancelEventResponse>, CancelEventCommandHandler>();
        services.AddScoped<ICommandHandler<AddEventParticipantCommand, AddEventParticipantResponse>, AddEventParticipantCommandHandler>();
        services.AddScoped<ICommandHandler<RemoveEventParticipantCommand, RemoveEventParticipantResponse>, RemoveEventParticipantCommandHandler>();
        services.AddScoped<ICommandHandler<AddReminderCommand, AddReminderResponse>, AddReminderCommandHandler>();
        services.AddScoped<ICommandHandler<RemoveReminderCommand, RemoveReminderResponse>, RemoveReminderCommandHandler>();
        services.AddScoped<IQueryHandler<GetFamilyTimelineQuery, FamilyTimelineResponse>, GetFamilyTimelineQueryHandler>();

        // External calendar connection slices
        services.AddScoped<ICommandHandler<ConnectOutlookAccountCommand, ExternalCalendarConnectionDetailResponse>, ConnectOutlookAccountCommandHandler>();
        services.AddScoped<ICommandHandler<StartOutlookAuthorizationCommand, OutlookAuthorizationUrlResponse>, StartOutlookAuthorizationCommandHandler>();
        services.AddScoped<ICommandHandler<ConfigureExternalCalendarConnectionCommand, ConfigureExternalCalendarConnectionResponse>, ConfigureExternalCalendarConnectionCommandHandler>();
        services.AddScoped<ICommandHandler<SyncExternalCalendarConnectionCommand, SyncExternalCalendarConnectionResponse>, SyncExternalCalendarConnectionCommandHandler>();
        services.AddScoped<ICommandHandler<SyncMemberExternalCalendarConnectionsCommand, SyncMemberExternalCalendarConnectionsResponse>, SyncMemberExternalCalendarConnectionsCommandHandler>();
        services.AddScoped<ICommandHandler<DisconnectExternalCalendarConnectionCommand, bool>, DisconnectExternalCalendarConnectionCommandHandler>();
        services.AddScoped<IQueryHandler<GetMemberExternalCalendarConnectionsQuery, IReadOnlyCollection<ExternalCalendarConnectionSummaryResponse>>, GetMemberExternalCalendarConnectionsQueryHandler>();
        services.AddScoped<IQueryHandler<GetExternalCalendarConnectionDetailQuery, ExternalCalendarConnectionDetailResponse>, GetExternalCalendarConnectionDetailQueryHandler>();
        services.AddScoped<IQueryHandler<GetExternalCalendarEntryQuery, GetExternalCalendarEntryResponse>, GetExternalCalendarEntryQueryHandler>();
        services.AddScoped<IQueryHandler<GetMemberAgendaQuery, MemberAgendaResponse>, GetMemberAgendaQueryHandler>();

        // Tasks slices
        services.AddScoped<ICommandHandler<CreateTaskCommand, CreateTaskResponse>, CreateTaskCommandHandler>();
        services.AddScoped<ICommandHandler<AssignTaskCommand, AssignTaskResponse>, AssignTaskCommandHandler>();
        services.AddScoped<ICommandHandler<CompleteTaskCommand, CompleteTaskResponse>, CompleteTaskCommandHandler>();
        services.AddScoped<ICommandHandler<CancelTaskCommand, CancelTaskResponse>, CancelTaskCommandHandler>();
        services.AddScoped<ICommandHandler<RescheduleTaskCommand, RescheduleTaskResponse>, RescheduleTaskCommandHandler>();
        services.AddScoped<ICommandHandler<CreateRoutineCommand, CreateRoutineResponse>, CreateRoutineCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateRoutineCommand, UpdateRoutineResponse>, UpdateRoutineCommandHandler>();
        services.AddScoped<ICommandHandler<PauseRoutineCommand, PauseRoutineResponse>, PauseRoutineCommandHandler>();
        services.AddScoped<ICommandHandler<ResumeRoutineCommand, ResumeRoutineResponse>, ResumeRoutineCommandHandler>();
        services.AddScoped<ICommandHandler<DeleteRoutineCommand, DeleteRoutineResponse>, DeleteRoutineCommandHandler>();
        services.AddScoped<ICommandHandler<ReassignTaskCommand, ReassignTaskResponse>, ReassignTaskCommandHandler>();
        services.AddScoped<ICommandHandler<UnassignTaskCommand, UnassignTaskResponse>, UnassignTaskCommandHandler>();
        services.AddScoped<IQueryHandler<GetRoutinesByFamilyQuery, RoutineListResponse>, GetRoutinesByFamilyQueryHandler>();

        // Calendar coordination slices (Phase 6)
        services.AddScoped<IQueryHandler<DetectCalendarConflictsQuery, CalendarConflictsResponse>, DetectCalendarConflictsQueryHandler>();
        services.AddScoped<IQueryHandler<SuggestEventParticipantsQuery, SuggestEventParticipantsResponse>, SuggestEventParticipantsQueryHandler>();
        services.AddScoped<IQueryHandler<ProposeAlternativeTimesQuery, ProposeAlternativeTimesResponse>, ProposeAlternativeTimesQueryHandler>();
        services.AddScoped<IQueryHandler<GetFamilyPlansQuery, FamilyPlansResponse>, GetFamilyPlansQueryHandler>();

        // Chore coordination slices (Phase 6)
        services.AddScoped<IQueryHandler<SuggestResponsibilityOwnerQuery, SuggestResponsibilityOwnerResponse>, SuggestResponsibilityOwnerQueryHandler>();
        services.AddScoped<IQueryHandler<GetResponsibilityBalanceQuery, ResponsibilityBalanceResponse>, GetResponsibilityBalanceQueryHandler>();
        services.AddScoped<IQueryHandler<DetectResponsibilityOverloadQuery, ResponsibilityOverloadResponse>, DetectResponsibilityOverloadQueryHandler>();

        // Household system slices (Phase 6)
        services.AddScoped<IQueryHandler<GetHouseholdAreasQuery, HouseholdAreasResponse>, GetHouseholdAreasQueryHandler>();
        services.AddScoped<ICommandHandler<ArchiveResponsibilityDomainCommand, ArchiveResponsibilityDomainResponse>, ArchiveResponsibilityDomainCommandHandler>();
        services.AddScoped<IQueryHandler<GetResponsibilityVisibilityQuery, ResponsibilityVisibilityResponse>, GetResponsibilityVisibilityQueryHandler>();
        services.AddScoped<IQueryHandler<GetMemberActivityQuery, MemberActivityResponse>, GetMemberActivityQueryHandler>();

        // Timeline enrichment slices (Phase 6)
        services.AddScoped<IQueryHandler<GetEnrichedTimelineQuery, EnrichedTimelineResponse>, GetEnrichedTimelineQueryHandler>();
        services.AddScoped<IQueryHandler<GetWeeklyGridQuery, WeeklyGridResponse>, GetWeeklyGridQueryHandler>();

        // Languages
        services.AddScoped<IQueryHandler<GetSupportedLanguagesQuery, SupportedLanguagesResponse>, GetSupportedLanguagesQueryHandler>();

        // Setup slices
        services.AddScoped<IQueryHandler<GetSetupStatusQuery, SetupStatusResponse>, GetSetupStatusQueryHandler>();
        services.AddScoped<ICommandHandler<InitializeSystemCommand, InitializeSystemResponse>, InitializeSystemCommandHandler>();

        // Shared Lists slices (V1.1)
        services.AddScoped<ICommandHandler<CreateListCommand, CreateListResponse>, CreateListCommandHandler>();
        services.AddScoped<ICommandHandler<AddItemToListCommand, AddItemToListResponse>, AddItemToListCommandHandler>();
        services.AddScoped<ICommandHandler<ToggleListItemCommand, ToggleListItemResponse>, ToggleListItemCommandHandler>();
        services.AddScoped<IQueryHandler<GetFamilyListsQuery, GetFamilyListsResponse>, GetFamilyListsQueryHandler>();
        services.AddScoped<IQueryHandler<GetListDetailQuery, GetListDetailResponse>, GetListDetailQueryHandler>();
        services.AddScoped<ICommandHandler<UpdateListItemCommand, UpdateListItemResponse>, UpdateListItemCommandHandler>();
        services.AddScoped<ICommandHandler<RemoveListItemCommand, bool>, RemoveListItemCommandHandler>();
        services.AddScoped<ICommandHandler<LinkListCommand, LinkListResponse>, LinkListCommandHandler>();
        services.AddScoped<ICommandHandler<UnlinkListCommand, bool>, UnlinkListCommandHandler>();
        services.AddScoped<ICommandHandler<CreateLinkedListForEventCommand, CreateListResponse>, CreateLinkedListForEventCommandHandler>();
        services.AddScoped<IDomainEventHandler<ShoppingListRequested>, CreateShoppingListFromMealPlanEventHandler>();
        services.AddScoped<IQueryHandler<GetListByLinkedEntityQuery, GetListByLinkedEntityResponse>, GetListByLinkedEntityQueryHandler>();
        services.AddScoped<ICommandHandler<RenameListCommand, RenameListResponse>, RenameListCommandHandler>();
        services.AddScoped<ICommandHandler<DeleteListCommand, bool>, DeleteListCommandHandler>();
        services.AddScoped<ICommandHandler<ReorderListItemsCommand, bool>, ReorderListItemsCommandHandler>();
        services.AddScoped<ICommandHandler<SetItemImportanceCommand, SetItemImportanceResponse>, SetItemImportanceCommandHandler>();
        services.AddScoped<ICommandHandler<SetItemTemporalCommand, SetItemTemporalResponse>, SetItemTemporalCommandHandler>();
        services.AddScoped<ICommandHandler<ClearItemTemporalCommand, ClearItemTemporalResponse>, ClearItemTemporalCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateListCommand, UpdateListResponse>, UpdateListCommandHandler>();
        services.AddScoped<ICommandHandler<SetItemContextCommand, SetItemContextResponse>, SetItemContextCommandHandler>();
        services.AddScoped<ICommandHandler<ArchiveListCommand, bool>, ArchiveListCommandHandler>();
        services.AddScoped<ICommandHandler<RestoreListCommand, bool>, RestoreListCommandHandler>();

        // Meal Planning slices
        services.AddScoped<ICommandHandler<CreateMealPlanCommand, CreateMealPlanResponse>, CreateMealPlanCommandHandler>();
        services.AddScoped<ICommandHandler<CreateRecipeCommand, CreateRecipeResponse>, CreateRecipeCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateMealSlotCommand, UpdateMealSlotResponse>, UpdateMealSlotCommandHandler>();
        services.AddScoped<ICommandHandler<CreateWeeklyTemplateCommand, CreateWeeklyTemplateResponse>, CreateWeeklyTemplateCommandHandler>();
        services.AddScoped<ICommandHandler<ApplyWeeklyTemplateCommand, ApplyWeeklyTemplateResponse>, ApplyWeeklyTemplateCommandHandler>();
        services.AddScoped<ICommandHandler<CopyMealPlanFromPreviousWeekCommand, CopyMealPlanFromPreviousWeekResponse>, CopyMealPlanFromPreviousWeekCommandHandler>();
        services.AddScoped<ICommandHandler<RequestShoppingListCommand, RequestShoppingListResponse>, RequestShoppingListCommandHandler>();
        services.AddScoped<IQueryHandler<GetMealPlanQuery, GetMealPlanResponse>, GetMealPlanQueryHandler>();
        services.AddScoped<IQueryHandler<GetFamilyRecipesQuery, GetFamilyRecipesResponse>, GetFamilyRecipesQueryHandler>();
        services.AddScoped<IQueryHandler<GetMealPlansForAgendaQuery, MealPlansForAgendaResponse>, GetMealPlansForAgendaQueryHandler>();
        services.AddScoped<ICommandHandler<UpdateRecipeCommand, UpdateRecipeResponse>, UpdateRecipeCommandHandler>();
        services.AddScoped<ICommandHandler<DeleteRecipeCommand, DeleteRecipeResponse>, DeleteRecipeCommandHandler>();
        services.AddScoped<ICommandHandler<AddRecipeIngredientCommand, AddRecipeIngredientResponse>, AddRecipeIngredientCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateRecipeIngredientCommand, UpdateRecipeIngredientResponse>, UpdateRecipeIngredientCommandHandler>();
        services.AddScoped<ICommandHandler<RemoveRecipeIngredientCommand, RemoveRecipeIngredientResponse>, RemoveRecipeIngredientCommandHandler>();
        services.AddScoped<IQueryHandler<GetRecipeDetailQuery, GetRecipeDetailResponse?>, GetRecipeDetailQueryHandler>();

        // Household asset identity, organization and lifecycle.
        services.AddScoped<ICommandHandler<RegisterAssetCommand, AssetResponse>, RegisterAssetCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateAssetCommand, AssetResponse>, UpdateAssetCommandHandler>();
        services.AddScoped<ICommandHandler<ArchiveAssetCommand, AssetResponse>, ArchiveAssetCommandHandler>();
        services.AddScoped<ICommandHandler<RestoreAssetCommand, AssetResponse>, RestoreAssetCommandHandler>();
        services.AddScoped<ICommandHandler<RegisterAssetLocationCommand, AssetLocationResponse>, RegisterAssetLocationCommandHandler>();
        services.AddScoped<IQueryHandler<GetAssetQuery, AssetResponse>, GetAssetQueryHandler>();
        services.AddScoped<IQueryHandler<GetAssetsQuery, IReadOnlyList<AssetResponse>>, GetAssetsQueryHandler>();
        services.AddScoped<IQueryHandler<GetAssetLocationsQuery, IReadOnlyList<AssetLocationResponse>>, GetAssetLocationsQueryHandler>();
        services.AddScoped<IQueryHandler<GetAssetCategoriesQuery, IReadOnlyList<string>>, GetAssetCategoriesQueryHandler>();

        return services;
    }
}
