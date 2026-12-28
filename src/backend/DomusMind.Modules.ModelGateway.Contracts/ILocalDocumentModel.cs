namespace DomusMind.Modules.ModelGateway.Contracts;

/// <summary>Local JSON completion for bounded document work that has already been authorized by the owning module.</summary>
public interface ILocalDocumentModel
{
    bool IsConfigured { get; }

    Task<LocalDocumentCompletion?> CompleteAsync(string instruction, string data, IReadOnlyList<string> pngPages,
        CancellationToken cancellationToken);
}

public sealed record LocalDocumentCompletion(string Json, string Model);
