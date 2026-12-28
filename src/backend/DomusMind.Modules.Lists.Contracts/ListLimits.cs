namespace DomusMind.Modules.Lists.Contracts;

/// <summary>Length limits other modules validate against before they call Lists. A Lists test keeps them equal to the domain.</summary>
public static class ListLimits
{
    public const int NameMaxLength = 200;
    public const int ItemNameMaxLength = 200;
}
