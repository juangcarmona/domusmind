using System.Text.Json.Serialization;

namespace DomusMind.Modules.Documents.Contracts;

public sealed record SetDocumentIndexRequest([property: JsonRequired] bool Enabled);

public sealed record SearchDocumentContentRequest(string Query, string Mode);

public sealed record RefreshDocumentIndexRequest(int FileRevision);
