using System.Security.Cryptography;
using System.Text;

namespace DomusMind.Modules.Operation;

/// <summary>
/// What a household manager must see before opening a home (BR-HOME-ACCESS). Opening the home is the consent for all of it.
/// The revision is a hash of the statements, so any change to the text asks every manager to read it again.
/// </summary>
internal static class HomeDisclosure
{
    public static readonly string[] Statements =
    [
        "Once you open this home, every linked member of your household can ask about its permitted sensors, device states and presence. Readings require an enabled connection and a reviewed, verified read operation.",
        "Linked members, including children, may ask for direct actions that Home Assistant publishes for classified, unrestricted ordinary devices. DomusMind checks who may act and shows the devices and exact values. The shown actions need one confirmation from the member who asked. Actions with effects that cannot be verified are unavailable.",
        "Only adults can act on security devices, and only from Chats in the web app. Telegram refuses and says where to do it.",
        "Each linked member can request a still image from an allowed camera in Chats after a separate operator review and verification. Only the requesting browser gets the image. DomusMind does not keep it or send it to a model. Camera images are unavailable in Telegram.",
        "Please note that images and answers sent to Telegram are also kept there, in the conversation.",
        "You can restrict any sensor or device in Settings. A new one cannot be read or used until a manager classifies it.",
        "Home Assistant keeps the devices, their state and its own automations; DomusMind does not change them.",
    ];

    public static string Revision { get; } = Hash(Statements);

    // The camera disclosure is identical in both revisions. Only discovered device actions need renewed review.
    internal static string LegacyRevision { get; } = Hash([
        Statements[0],
        "The current connection setup verifies readings only, so device actions are unavailable. When a device service is separately reviewed and verified, each action is shown first and needs one confirmation by the member who asked, including children acting on ordinary devices.",
        .. Statements.Skip(2),
    ]);

    private static string Hash(IEnumerable<string> statements) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', statements))))[..16];
}
