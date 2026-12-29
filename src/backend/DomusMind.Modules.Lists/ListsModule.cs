using DomusMind.Domain.Responsibilities.Events;
using Microsoft.Extensions.DependencyInjection.Extensions;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Notifications;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Domain.MealPlanning.Events;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.Lists.Persistence;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Modules.Lists;

public static class ListsModule
{
    public static IServiceCollection AddListsHandlers(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<CreateList.Command, CreateListResponse>, CreateList.Handler>();
        services.AddScoped<IQueryHandler<GetFamilyLists.Query, GetFamilyListsResponse>, GetFamilyLists.Handler>();
        services.AddScoped<IQueryHandler<GetListDetail.Query, GetListDetailResponse>, GetListDetail.Handler>();
        services.AddScoped<ICommandHandler<AddItemToList.Command, AddItemToListResponse>, AddItemToList.Handler>();
        services.AddScoped<ICommandHandler<ToggleListItem.Command, ToggleListItemResponse>, ToggleListItem.Handler>();
        services.AddScoped<ICommandHandler<UpdateListItem.Command, UpdateListItemResponse>, UpdateListItem.Handler>();
        services.AddScoped<ICommandHandler<RemoveListItem.Command, bool>, RemoveListItem.Handler>();
        services.AddScoped<ICommandHandler<LinkList.Command, LinkListResponse>, LinkList.Handler>();
        services.AddScoped<ICommandHandler<UnlinkList.Command, bool>, UnlinkList.Handler>();
        services.AddScoped<ICommandHandler<CreateLinkedListForEvent.Command, CreateListResponse>, CreateLinkedListForEvent.Handler>();
        services.AddScoped<IQueryHandler<GetListByLinkedEntity.Query, GetListByLinkedEntityResponse>, GetListByLinkedEntity.Handler>();
        services.AddScoped<ICommandHandler<RenameList.Command, RenameListResponse>, RenameList.Handler>();
        services.AddScoped<IValidator<RenameList.Command>, RenameList.Validator>();
        services.AddScoped<ICommandHandler<DeleteList.Command, bool>, DeleteList.Handler>();
        services.AddScoped<ICommandHandler<ReorderListItems.Command, bool>, ReorderListItems.Handler>();
        services.AddScoped<ICommandHandler<UpdateList.Command, UpdateListResponse>, UpdateList.Handler>();
        services.AddScoped<ICommandHandler<ArchiveList.Command, bool>, ArchiveList.Handler>();
        services.AddScoped<ICommandHandler<RestoreList.Command, bool>, RestoreList.Handler>();
        services.AddScoped<ICommandHandler<SetItemImportance.Command, SetItemImportanceResponse>, SetItemImportance.Handler>();
        services.AddScoped<ICommandHandler<SetItemTemporal.Command, SetItemTemporalResponse>, SetItemTemporal.Handler>();
        services.AddScoped<ICommandHandler<ClearItemTemporal.Command, ClearItemTemporalResponse>, ClearItemTemporal.Handler>();
        services.AddScoped<ICommandHandler<SetItemContext.Command, SetItemContextResponse>, SetItemContext.Handler>();
        services.AddScoped<IDomainEventHandler<ShoppingListRequested>, CreateShoppingListFromMealPlan>();
        services.AddScoped<IDomainEventHandler<ResponsibilityDomainArchived>, ForgetArchivedArea>();
        services.AddScoped<IAssistantListReader, AssistantListReader>();
        services.AddScoped<IListItemCountReader, ListItemCountReader>();
        services.AddScoped<IListPresenceReader, ListPresenceReader>();
        services.AddScoped<IListProposalReader, ListProposalReader>();
        services.AddScoped<ISharedListCatalogReader, SharedListCatalogReader>();
        services.AddScoped<ITemporalListReader, TemporalListReader>();
        services.AddHouseholdListReads();
        services.AddScoped<IListWriter, ListWriter>();
        services.AddScoped<IListQueries, ListQueries>();
        services.AddScoped<IShoppingLists, ShoppingLists>();
        return services;
    }

    public static IServiceCollection AddHouseholdListReads(this IServiceCollection services)
    {
        services.TryAddScoped<ISharedTemporalListReader, TemporalListReader>();
        return services.AddScoped<IHouseholdListReader, HouseholdListReader>();
    }

    public static IEndpointRouteBuilder MapListsEndpoints(this IEndpointRouteBuilder routes)
    {
        CreateList.MapEndpoint(routes);
        GetFamilyLists.MapEndpoint(routes);
        GetListDetail.MapEndpoint(routes);
        StreamListChanges.MapEndpoint(routes);
        AddItemToList.MapEndpoint(routes);
        ToggleListItem.MapEndpoint(routes);
        UpdateListItem.MapEndpoint(routes);
        RemoveListItem.MapEndpoint(routes);
        LinkList.MapEndpoint(routes);
        UnlinkList.MapEndpoint(routes);
        CreateLinkedListForEvent.MapEndpoint(routes);
        GetListByLinkedEntity.MapEndpoint(routes);
        RenameList.MapEndpoint(routes);
        DeleteList.MapEndpoint(routes);
        ReorderListItems.MapEndpoint(routes);
        UpdateList.MapEndpoint(routes);
        ArchiveList.MapEndpoint(routes);
        RestoreList.MapEndpoint(routes);
        SetItemImportance.MapEndpoint(routes);
        SetItemTemporal.MapEndpoint(routes);
        ClearItemTemporal.MapEndpoint(routes);
        SetItemContext.MapEndpoint(routes);
        return routes;
    }

    public static IServiceCollection AddListsPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("domusmind");
        services.AddDbContext<ListsDbContext>(options => ListsPersistence.Configure(options, connectionString));
        services.AddScoped<IEventLogCommitParticipant, ListsEventCommitParticipant>();
        return services;
    }

    public static IServiceCollection AddListsRealtime(this IServiceCollection services)
    {
        services.AddSingleton<ListChangeNotifier>();
        services.AddSingleton<IListChangeNotifier>(sp => sp.GetRequiredService<ListChangeNotifier>());
        services.AddSingleton<IListChangePublisher>(sp => sp.GetRequiredService<ListChangeNotifier>());
        return services;
    }

    public static async Task MigrateListsAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ListsDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
    }
}
