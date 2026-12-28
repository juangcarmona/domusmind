using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Domain;

namespace DomusMind.Api.Tests.Operation;

/// <summary>A household of synthetic accounts for the home tests. Nobody here is a real person.</summary>
internal sealed class FakeMembers : IHomeMembers
{
    private readonly Dictionary<(Guid Family, Guid User), HomeMember> members = [];

    public static readonly Guid FamilyId = Guid.Parse("00000000-0000-0000-0000-00000000f001");
    public static readonly Guid OtherFamilyId = Guid.Parse("00000000-0000-0000-0000-00000000f002");
    public static readonly Guid ManagerUser = Guid.Parse("00000000-0000-0000-0000-00000000a001");
    public static readonly Guid AdultUser = Guid.Parse("00000000-0000-0000-0000-00000000a002");
    public static readonly Guid ChildUser = Guid.Parse("00000000-0000-0000-0000-00000000a003");
    public static readonly Guid StrangerUser = Guid.Parse("00000000-0000-0000-0000-00000000a004");

    public FakeMembers()
    {
        members[(FamilyId, ManagerUser)] = new(Guid.NewGuid(), IsAdult: true, IsManager: true);
        members[(FamilyId, AdultUser)] = new(Guid.NewGuid(), IsAdult: true, IsManager: false);
        members[(FamilyId, ChildUser)] = new(Guid.NewGuid(), IsAdult: false, IsManager: false);
        members[(OtherFamilyId, StrangerUser)] = new(Guid.NewGuid(), IsAdult: true, IsManager: true);
    }

    public Task<HomeMember?> FindLinkedAsync(Guid familyId, Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(members.TryGetValue((familyId, userId), out var member) ? member : null);
}

internal static class HomeSeed
{
    public const string KitchenTemperature = "sensor.kitchen_temperature";
    public const string LivingRoomLight = "light.living_room";
    public const string GarageDoor = "cover.garage_door";

    /// <summary>A reviewed, enabled connection with classified entities, opened to <paramref name="family"/> by its manager.</summary>
    public static HomeAssistantConnection Ready(Guid? family = null, string name = "Main house", Guid? homeId = null, bool open = true)
    {
        var home = HomeAssistantConnection.Create(Guid.NewGuid(), homeId ?? Guid.NewGuid(), name);
        home.SetConfigured(true);
        home.SetEnabled(true);
        foreach (var operation in new[] { "read-state", "call-service" })
        {
            home.ObserveOperation(operation, "v1", true);
            home.ReviewOperation(operation, "v1");
        }

        home.ObserveEntities([KitchenTemperature, LivingRoomLight, GarageDoor]);
        home.ClassifyEntity(KitchenTemperature, "Kitchen", "temperature", false);
        home.ClassifyEntity(LivingRoomLight, "Living room", "light", false);
        home.ClassifyEntity(GarageDoor, "Garage", "door", true);
        home.AssignToFamily(family ?? FakeMembers.FamilyId);
        if (open) home.OpenToFamily(family ?? FakeMembers.FamilyId, Guid.NewGuid(), DateTimeOffset.UtcNow);
        return home;
    }

    public static SimulatedHomeAssistant Simulated(TimeProvider time)
    {
        var simulated = new SimulatedHomeAssistant(time);
        simulated.Set(KitchenTemperature, "21", "°C", time.GetUtcNow().AddMinutes(-42));
        simulated.Set(LivingRoomLight, "on", null, time.GetUtcNow().AddMinutes(-3));
        simulated.Set(GarageDoor, "closed", null, time.GetUtcNow().AddMinutes(-3));
        return simulated;
    }
}
