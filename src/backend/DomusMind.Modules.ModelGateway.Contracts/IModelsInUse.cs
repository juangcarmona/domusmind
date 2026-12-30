namespace DomusMind.Modules.ModelGateway.Contracts;

/// <summary>The models that may answer the household now, so that the product can say who processes a request before it is made.</summary>
public interface IModelsInUse
{
    IReadOnlyList<ModelInUse> List();
}

public sealed record ModelInUse(string Name, string Model, bool IsLocal);
