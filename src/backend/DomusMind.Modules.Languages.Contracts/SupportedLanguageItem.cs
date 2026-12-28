namespace DomusMind.Modules.Languages.Contracts;

public sealed record SupportedLanguageItem(
    string Code,
    string Culture,
    string DisplayName,
    string NativeDisplayName,
    bool IsDefault,
    int SortOrder);
