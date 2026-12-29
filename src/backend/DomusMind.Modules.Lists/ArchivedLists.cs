using DomusMind.Domain.Lists;
using DomusMind.Modules.Lists.Contracts;

namespace DomusMind.Modules.Lists;

internal static class ArchivedLists
{
    /// <summary>Refuses a change to the items of an archived list with a reason that the caller can show.</summary>
    internal static void RequireActive(this SharedList list)
    {
        if (list.IsArchived)
            throw new ListException(ListErrorCode.ListArchived, "This list is archived. Restore it to change its items.");
    }
}
