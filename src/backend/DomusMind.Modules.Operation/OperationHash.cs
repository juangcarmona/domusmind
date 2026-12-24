using System.Security.Cryptography;
using System.Text;

namespace DomusMind.Modules.Operation;

internal static class OperationHash
{
    /// <summary>Lower-case hex SHA-256 of the text.</summary>
    public static string Sha256(string text) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
}
