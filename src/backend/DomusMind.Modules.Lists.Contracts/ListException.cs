namespace DomusMind.Modules.Lists.Contracts;

public enum ListErrorCode
{
    InvalidInput,
    AccessDenied,
    ListNotFound,
    ItemNotFound,
    ListArchived,
}

public sealed class ListException : Exception
{
    public ListErrorCode Code { get; }

    public ListException(ListErrorCode code, string message) : base(message)
    {
        Code = code;
    }
}
