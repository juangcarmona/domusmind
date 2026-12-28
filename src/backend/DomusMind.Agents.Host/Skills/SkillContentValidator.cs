using System.Text;
using System.Text.Json;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace DomusMind.Agents.Host.Skills;

/// <summary>
/// Validation before storing: a known format, not empty, within the size limit, text and not binary, and the declared format
/// must parse (JSON, YAML, or Markdown whose optional front matter is a YAML mapping). Returns a refusal code or null.
/// The text is only parsed, never executed or interpreted as instructions to the host.
/// </summary>
internal static class SkillContentValidator
{
    private static readonly JsonDocumentOptions JsonOptions = new() { MaxDepth = 32, CommentHandling = JsonCommentHandling.Disallow, AllowTrailingCommas = false };

    public static string? Validate(string format, string content)
    {
        if (!SkillFormats.All.Contains(format, StringComparer.Ordinal)) return SkillRefusals.UnknownFormat;
        if (string.IsNullOrWhiteSpace(content)) return SkillRefusals.Empty;
        if (content.Length > SkillLimits.MaxContentChars) return SkillRefusals.TooLarge;
        if (IsBinary(content)) return SkillRefusals.Binary;
        return format switch
        {
            SkillFormats.Json => ParsesAsJson(content) ? null : SkillRefusals.InvalidJson,
            SkillFormats.Yaml => ParsesAsYaml(content, requireMapping: false) ? null : SkillRefusals.InvalidYaml,
            _ => FrontMatterIsValid(content) ? null : SkillRefusals.InvalidFrontMatter,
        };
    }

    /// <summary>Binary means a control character other than tab, line feed and carriage return, or a broken UTF-16 sequence.</summary>
    private static bool IsBinary(string content)
    {
        for (var i = 0; i < content.Length;)
        {
            if (!Rune.TryGetRuneAt(content, i, out var rune)) return true;
            if (Rune.IsControl(rune) && rune.Value is not ('\t' or '\n' or '\r')) return true;
            i += rune.Utf16SequenceLength;
        }

        return false;
    }

    private static bool ParsesAsJson(string content)
    {
        try
        {
            using var _ = JsonDocument.Parse(content, JsonOptions);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool ParsesAsYaml(string content, bool requireMapping)
    {
        try
        {
            var stream = new YamlStream();
            stream.Load(new StringReader(content));
            return stream.Documents.Count > 0 && (!requireMapping || stream.Documents[0].RootNode is YamlMappingNode);
        }
        catch (Exception ex) when (ex is YamlException or InvalidOperationException or ArgumentException)
        {
            // The YAML scanner reports some malformed input as InvalidOperationException; any of them means the text is not valid YAML.
            return false;
        }
    }

    private static bool FrontMatterIsValid(string content)
    {
        var lines = content.Split('\n');
        if (lines[0].TrimEnd('\r') != "---") return true;
        var close = Array.FindIndex(lines, 1, line => line.TrimEnd('\r') == "---");
        return close > 0 && ParsesAsYaml(string.Join('\n', lines[1..close]), requireMapping: true);
    }
}
