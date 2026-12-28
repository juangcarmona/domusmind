using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Modules.Family.Contracts;

namespace DomusMind.Modules.Documents;

internal sealed record SetFamilyFilesFolder(Guid FamilyId, Guid UserId, string ExpectedFolder, string Folder) : ICommand<bool>;

internal sealed class SetFamilyFilesFolderHandler(DocumentAccess access, FamilyFilesLocation location,
    IHouseholdFileMembers households) : ICommandHandler<SetFamilyFilesFolder, bool>
{
    public async Task<bool> Handle(SetFamilyFilesFolder command, CancellationToken ct)
    {
        var member = await access.RequireMemberAsync(command.FamilyId, command.UserId, ct, requirePilot: false);
        if (!await access.IsManagerAsync(command.FamilyId, member, ct)
            || !await households.IsOnlyHouseholdAsync(command.FamilyId, ct))
            throw new DocumentException(403, "document_access_denied");

        location.Relocate(command.ExpectedFolder, command.Folder);
        return true;
    }
}
