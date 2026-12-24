namespace DomusMind.Modules.Languages.Contracts;

/// <summary>Port other modules use to ask which languages the installation supports.</summary>
public interface ISupportedLanguageReader
{
    Task<IReadOnlyCollection<SupportedLanguageItem>> GetActiveAsync(CancellationToken cancellationToken = default);

    Task<bool> IsActiveAsync(string code, CancellationToken cancellationToken = default);
}
