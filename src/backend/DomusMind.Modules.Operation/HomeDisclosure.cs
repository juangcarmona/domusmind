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
        "The current connection setup verifies readings only, so device actions are unavailable. When a device service is separately reviewed and verified, each action is shown first and needs one confirmation by the member who asked, including children acting on ordinary devices.",
        "Only adults can act on security devices, and only from Chats in the web app. Telegram refuses and says where to do it.",
        "Camera images are unavailable in this version. When supported, an image is delivered to the person or group that asked. It is not sent to a model and DomusMind does not keep it; the history keeps only that an image was shown.",
        "Please note that images and answers sent to Telegram are also kept there, in the conversation.",
        "You can restrict any sensor or device in Settings. A new one cannot be read or used until a manager classifies it.",
        "Home Assistant keeps the devices, their state and its own automations; DomusMind does not change them.",
    ];

    public static string Revision { get; } = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', Statements))))[..16];
}
