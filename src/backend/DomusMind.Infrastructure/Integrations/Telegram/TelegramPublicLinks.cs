using DomusMind.Application.Abstractions.Integrations.Telegram;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.Integrations.Telegram;

public sealed class TelegramPublicLinks(IOptionsMonitor<TelegramOptions> options) : ITelegramPublicLinks
{
    public string? InboxCaptureUrl => Build("inbox");

    public string? DocumentUrl(Guid documentId) => Build($"documents/{documentId:D}");

    private string? Build(string path) => Uri.TryCreate(options.CurrentValue.ApplicationBaseUrl, UriKind.Absolute, out var uri)
        && uri.Scheme is "http" or "https" && string.IsNullOrEmpty(uri.UserInfo)
        && string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment)
        ? new Uri(uri.AbsoluteUri.TrimEnd('/') + "/" + path).AbsoluteUri : null;
}
