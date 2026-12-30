using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Modules.ModelGateway.Contracts;
using DomusMind.Contracts.Chats.Telegram;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class TelegramReadDisclosurePolicy(IModelsInUse models, ITelegramPublicLinks links)
{
    private const string PolicyVersion = "telegram-group-read-2026-12-14-v1";
    public Task<TelegramReadDisclosures> ReadAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var inUse = models.List();
        var revision = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(PolicyVersion + ":" + JsonSerializer.Serialize(inUse))));
        return Task.FromResult(new TelegramReadDisclosures(revision,
            inUse.Select(x => new TelegramProviderDisclosure(x.Name, x.IsLocal ? "Local" : "Hosted", x.Model)).ToArray(), links.InboxCaptureUrl));
    }
}
