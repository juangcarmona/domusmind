namespace DomusMind.Modules.Languages.Contracts;

public sealed record SupportedLanguagesResponse(
    IReadOnlyCollection<SupportedLanguageItem> Languages);
