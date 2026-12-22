namespace DomusMind.Infrastructure.Integrations.Herd;

public sealed class HerdDocumentAnswersOptions
{
    public const string SectionName = "HerdDocumentAnswers";
    internal const string Route = "/family/v1/document-answers";

    public bool Enabled { get; set; }
    public bool PersonalQuestionsEnabled { get; set; } = true;
    public string Endpoint { get; set; } = "";
    public string TrustCertificateFile { get; set; } = "";
    public string ClientCertificateFile { get; set; } = "";
    public string ClientPrivateKeyFile { get; set; } = "";

    internal Uri? GetEndpoint() =>
        Enabled && Uri.TryCreate(Endpoint, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps &&
        uri.AbsolutePath == Route && uri.UserInfo.Length == 0 && uri.Query.Length == 0 && uri.Fragment.Length == 0
            ? uri
            : null;
}
