namespace DomusMind.Modules.Documents.Contracts;

public sealed record TelegramDocumentImportModel(Guid? DocumentId, string State, string? IndexState, DateTime CapturedAtUtc);

public sealed record TelegramDocumentImportsModel(bool Available, string? BotUsername, IReadOnlyList<TelegramDocumentImportModel> Imports);
