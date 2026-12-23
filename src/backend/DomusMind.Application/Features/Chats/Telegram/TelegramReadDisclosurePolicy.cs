using System.Security.Cryptography;
using System.Text;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Abstractions.Integrations.Herd;
using DomusMind.Application.Features.Chats.Assistant;
using DomusMind.Contracts.Chats.Telegram;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class TelegramReadDisclosurePolicy(IAssistantProviderRouteStore routes, ITelegramPublicLinks links, IHerdFamilySynthesisClient? herd = null)
{
    private const string HerdPolicyRevision = "herd-family-1-agenda-lists-2026-12-21";
    private const string PolicyVersion = "telegram-group-read-2026-12-14-v1";
    public async Task<(TelegramReadDisclosures Model, AssistantProviderRoute Route, string Fingerprint)> ReadAsync(Guid familyId, CancellationToken ct)
    {
        var route = await routes.GetAsync(familyId, ct);
        var fingerprint = AssistantProviderRouteFingerprint.Compute(route);
        var revision = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(PolicyVersion + ":" + fingerprint)));
        return (new(revision,
            "El grupo completo verá las respuestas. Telegram recibe el texto y aplica sus propias condiciones y retención. " +
            "Si autorizas inferencia, los proveedores y posibles alternativas indicados reciben sólo la pregunta original y los datos compartidos del alcance autorizado; su retención es independiente. " +
            "DomusMind no guarda conversaciones: elimina preguntas y respuestas al terminar y como máximo en 24 horas; metadatos de entrega en 30 días y auditoría en 90 días tras revocar. " +
            "Revocar no retira copias enviadas. Para borrar un mensaje usa Mantener pulsado → Eliminar en Telegram, según tus permisos; no se garantiza su retirada de otros dispositivos.",
            route.Targets.Select(x => new TelegramProviderDisclosure(x.Id, x.Name, x.Hosting, x.Model)).ToArray(), links.InboxCaptureUrl, herd is null ? null : HerdPolicyRevision), route, fingerprint);
    }
}
