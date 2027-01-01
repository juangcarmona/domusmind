using DomusMind.Domain.Abstractions;
using DomusMind.Domain.Family;
using DomusMind.Domain.MealPlanning.Enums;
using DomusMind.Domain.MealPlanning.Events;
using DomusMind.Domain.MealPlanning.ValueObjects;

namespace DomusMind.Domain.MealPlanning.Entities;

internal sealed class MealPlan : AggregateRoot<MealPlanId>
{
    public FamilyId FamilyId { get; private set; }

    public DateOnly WeekStart { get; private set; }

    public DateOnly WeekEnd => WeekStart.AddDays(6);

    public MealPlanStatus Status { get; private set; }

    public WeeklyTemplateId? AppliedTemplateId { get; private set; }

    public Guid? ShoppingListId { get; private set; }

    public int ShoppingListVersion { get; private set; }

    public DateTime? LastDerivedAt { get; private set; }

    public bool AffectsWholeHousehold { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime UpdatedAtUtc { get; private set; }

    private readonly List<MealSlot> _mealSlots = new();
    public IReadOnlyList<MealSlot> MealSlots => _mealSlots.AsReadOnly();

    /// <summary>The date of a day of the week in this plan, which can start on any of them.</summary>
    public DateOnly DateOf(Enums.DayOfWeek day) => WeekStart.AddDays(((int)day - ((int)WeekStart.DayOfWeek + 6) % 7 + 7) % 7);

    // Parameterless constructor for EF Core
    private MealPlan() : base(default!)
    {
        FamilyId = default;
    }

    private MealPlan(
        MealPlanId id,
        FamilyId familyId,
        DateOnly weekStart,
        bool affectsWholeHousehold,
        DateTime createdAtUtc) : base(id)
    {
        FamilyId = familyId;
        WeekStart = weekStart;
        Status = MealPlanStatus.Draft;
        AffectsWholeHousehold = affectsWholeHousehold;
        ShoppingListVersion = 0;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;

        MaterializeSlots(id, createdAtUtc);
    }

    private void MaterializeSlots(MealPlanId planId, DateTime createdAtUtc)
    {
        var allDays = Enum.GetValues<Enums.DayOfWeek>();
        var allMealTypes = new[]
        {
            MealType.Breakfast,
            MealType.MidMorningSnack,
            MealType.Lunch,
            MealType.AfternoonSnack,
            MealType.Dinner
        };

        foreach (var day in allDays)
        {
            foreach (var mealType in allMealTypes)
            {
                _mealSlots.Add(MealSlot.CreateEmpty(
                    MealSlotId.New(), day, mealType, planId, createdAtUtc));
            }
        }
    }

    public static MealPlan Create(
        MealPlanId id,
        FamilyId familyId,
        DateOnly weekStart,
        bool affectsWholeHousehold,
        DateTime createdAtUtc)
    {
        var mealPlan = new MealPlan(id, familyId, weekStart, affectsWholeHousehold, createdAtUtc);
        mealPlan.RaiseDomainEvent(new MealPlanCreated(Guid.NewGuid(), id.Value, familyId.Value, weekStart, createdAtUtc));
        return mealPlan;
    }

    public static MealPlan CreateFromTemplate(
        MealPlanId id,
        FamilyId familyId,
        DateOnly weekStart,
        WeeklyTemplate template,
        DateTime createdAtUtc)
    {
        var mealPlan = new MealPlan(id, familyId, weekStart, true, createdAtUtc);
        mealPlan.AppliedTemplateId = template.Id;

        foreach (var templateSlot in template.MealSlotTemplates)
        {
            var slot = mealPlan._mealSlots.FirstOrDefault(
                s => s.DayOfWeek == templateSlot.DayOfWeek && s.MealType == templateSlot.MealType);

            slot?.CopyFrom(
                templateSlot.MealSourceType,
                templateSlot.RecipeId,
                templateSlot.FreeText,
                templateSlot.Notes,
                templateSlot.IsOptional,
                templateSlot.IsLocked,
                createdAtUtc);
        }

        mealPlan.RaiseDomainEvent(new MealPlanCreated(Guid.NewGuid(), id.Value, familyId.Value, weekStart, createdAtUtc));
        mealPlan.RaiseDomainEvent(new WeeklyTemplateApplied(Guid.NewGuid(), template.Id.Value, id.Value, createdAtUtc));
        return mealPlan;
    }

    public static MealPlan CopyFromPlan(
        MealPlanId id,
        FamilyId familyId,
        DateOnly weekStart,
        MealPlan sourcePlan,
        DateTime createdAtUtc)
    {
        var mealPlan = new MealPlan(id, familyId, weekStart, sourcePlan.AffectsWholeHousehold, createdAtUtc);

        foreach (var sourceSlot in sourcePlan.MealSlots)
        {
            var slot = mealPlan._mealSlots.FirstOrDefault(
                s => s.DayOfWeek == sourceSlot.DayOfWeek && s.MealType == sourceSlot.MealType);

            slot?.CopyFrom(
                sourceSlot.MealSourceType,
                sourceSlot.RecipeId,
                sourceSlot.FreeText,
                sourceSlot.Notes,
                sourceSlot.IsOptional,
                sourceSlot.IsLocked,
                createdAtUtc);
        }

        mealPlan.RaiseDomainEvent(new MealPlanCreated(Guid.NewGuid(), id.Value, familyId.Value, weekStart, createdAtUtc));
        mealPlan.RaiseDomainEvent(new MealPlanCopiedFromPreviousWeek(Guid.NewGuid(), sourcePlan.Id.Value, id.Value, createdAtUtc));
        return mealPlan;
    }

    public void UpdateSlot(
        Enums.DayOfWeek dayOfWeek,
        MealType mealType,
        MealSourceType mealSourceType,
        RecipeId? recipeId,
        string? freeText,
        string? notes,
        bool? isOptional,
        bool? isLocked,
        DateTime updatedAtUtc)
    {
        if (Status == MealPlanStatus.Completed)
            throw new InvalidOperationException("Cannot modify a completed meal plan.");

        var slot = _mealSlots.FirstOrDefault(s => s.DayOfWeek == dayOfWeek && s.MealType == mealType)
            ?? throw new InvalidOperationException($"Slot {dayOfWeek}/{mealType} not found.");

        // Must pass isLocked=false to unlock before mutating
        if (slot.IsLocked && isLocked != false)
            throw new InvalidOperationException($"Slot {dayOfWeek}/{mealType} is locked. Pass isLocked=false to unlock.");

        MealSlot.RequireContent(mealSourceType, recipeId, freeText);

        slot.Assign(mealSourceType, recipeId, freeText, notes, isOptional, isLocked, updatedAtUtc);
        UpdatedAtUtc = updatedAtUtc;

        if (mealSourceType == MealSourceType.Unplanned)
            RaiseDomainEvent(new MealSlotCleared(Guid.NewGuid(), Id.Value, dayOfWeek, mealType, updatedAtUtc));
        else
            RaiseDomainEvent(new MealSlotAssigned(Guid.NewGuid(), Id.Value, dayOfWeek, mealType, mealSourceType, recipeId?.Value, freeText, updatedAtUtc));
    }

    /// <summary>Makes the Draft the working plan of its week. Only a person does it: the calendar never does.</summary>
    public void Activate(DateTime now)
    {
        if (Status != MealPlanStatus.Draft)
            throw new InvalidOperationException("Only a Draft meal plan can be activated.");

        Status = MealPlanStatus.Active;
        UpdatedAtUtc = now;
        RaiseDomainEvent(new MealPlanActivated(Guid.NewGuid(), Id.Value, FamilyId.Value, now));
    }

    /// <summary>Closes the week for good. A Completed plan is history: it does not change and does not reopen.</summary>
    public void Finish(DateTime now)
    {
        if (Status != MealPlanStatus.Active)
            throw new InvalidOperationException("Only an Active meal plan can be finished.");

        Status = MealPlanStatus.Completed;
        UpdatedAtUtc = now;
        RaiseDomainEvent(new MealPlanCompleted(Guid.NewGuid(), Id.Value, FamilyId.Value, now));
    }

    public void RequestShoppingList(Guid shoppingListId, string shoppingListName, DateTime now, Guid? createdByMemberId = null)
    {
        if (Status == MealPlanStatus.Completed)
            throw new InvalidOperationException("Cannot modify a completed meal plan.");

        var hasRecipeSlot = _mealSlots.Any(s => s.MealSourceType == MealSourceType.Recipe && s.RecipeId.HasValue);
        if (!hasRecipeSlot)
            throw new InvalidOperationException("Cannot derive a shopping list: no recipe slots are assigned.");

        ShoppingListId = shoppingListId;
        ShoppingListVersion++;
        LastDerivedAt = now;
        UpdatedAtUtc = now;

        RaiseDomainEvent(new ShoppingListRequested(
            Guid.NewGuid(), Id.Value, FamilyId.Value, shoppingListId, shoppingListName, now, createdByMemberId));
    }
}
