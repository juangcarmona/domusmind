using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Lists.Persistence;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using DomusMind.Domain.Lists.Events;
using DomusMind.Domain.Lists.ValueObjects;
using DomusMind.Domain.MealPlanning.Events;
using DomusMind.Modules.MealPlanning.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Lists;

internal sealed class CreateShoppingListFromMealPlan
    : IDomainEventHandler<ShoppingListRequested>
{
    private readonly ListsDbContext _dbContext;
    private readonly IEventLogWriter _eventLogWriter;
    private readonly IShoppingListSourceReader _source;

    public CreateShoppingListFromMealPlan(
        ListsDbContext dbContext,
        IEventLogWriter eventLogWriter,
        IShoppingListSourceReader source)
    {
        _dbContext = dbContext;
        _eventLogWriter = eventLogWriter;
        _source = source;
    }

    public async Task Handle(ShoppingListRequested domainEvent, CancellationToken cancellationToken)
    {
        var listId = ListId.From(domainEvent.ShoppingListId);
        var existingList = await _dbContext.Set<SharedList>()
            .AsNoTracking()
            .FirstOrDefaultAsync(list => list.Id == listId, cancellationToken);

        if (existingList is not null)
        {
            if (existingList.FamilyId.Value != domainEvent.FamilyId
                || existingList.LinkedEntityType != "MealPlan"
                || existingList.LinkedEntityId != domainEvent.MealPlanId)
            {
                throw new InvalidOperationException(
                    $"Shopping list '{domainEvent.ShoppingListId}' already exists for a different request.");
            }

            return;
        }

        var ingredients = await _source.GetIngredientsAsync(domainEvent.MealPlanId,
            domainEvent.FamilyId, cancellationToken);

        var sharedList = SharedList.Create(
            listId,
            FamilyId.From(domainEvent.FamilyId),
            ListName.Create(domainEvent.ShoppingListName),
            ListKind.Create("shopping"),
            areaId: null,
            linkedEntityType: "MealPlan",
            linkedEntityId: domainEvent.MealPlanId,
            createdAtUtc: domainEvent.OccurredAtUtc, createdByMemberId: domainEvent.CreatedByMemberId);

        foreach (var ingredient in ingredients)
        {
            var quantity = ingredient.Quantity.HasValue
                ? $"{ingredient.Quantity.Value}{(string.IsNullOrEmpty(ingredient.Unit) ? "" : " " + ingredient.Unit)}"
                : null;

            sharedList.AddItem(
                ListItemId.New(),
                ListItemName.Create(ingredient.Name),
                quantity,
                note: null,
                domainEvent.OccurredAtUtc, domainEvent.CreatedByMemberId);
        }

        _dbContext.Set<SharedList>().Add(sharedList);
        await _eventLogWriter.WriteAsync([sharedList], cancellationToken);
        sharedList.ClearDomainEvents();
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
