namespace DomusMind.Modules.Operation.Contracts;

public sealed record HomeDirectoryModel(bool CanManage, IReadOnlyList<HomeDirectoryEntryModel> Homes);

public sealed record HomeDirectoryEntryModel(Guid Id, string Name, string Status, IReadOnlyList<Guid> ConnectionIds,
    IReadOnlyList<HomeDirectoryRoomModel> Rooms, bool HasCameras);

public sealed record HomeDirectoryRoomModel(string Name, int DeviceCount, IReadOnlyList<HomeDirectoryDeviceModel> Devices);

public sealed record HomeDirectoryDeviceModel(Guid ConnectionId, string EntityId, string? Kind);
