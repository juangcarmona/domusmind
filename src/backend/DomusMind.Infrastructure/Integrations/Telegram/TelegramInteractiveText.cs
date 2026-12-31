using System.Text;
using DomusMind.Application.Abstractions.Integrations.Telegram;

namespace DomusMind.Infrastructure.Integrations.Telegram;

// Telegram receives plain text and trusted UTF-16 offsets. Model text never supplies entities, markup or URLs.
internal sealed record TelegramInteractiveText(string Text, IReadOnlyList<TelegramBoldSpan> Bold)
{
    internal static TelegramInteractiveText Parse(string text)
    {
        var output = new StringBuilder(text.Length);
        var spans = new List<TelegramBoldSpan>();
        var next = 0;
        var opening = -1;
        for (var index = 0; index < text.Length; index++)
        {
            if (text[index] is '\r' or '\n') opening = -1;
            if (text[index] != '*') continue;
            var start = index;
            while (index + 1 < text.Length && text[index + 1] == '*') index++;
            if (index - start != 1 || start > 0 && text[start - 1] == '\\')
            {
                opening = -1;
                continue;
            }
            if (opening < 0)
            {
                opening = start;
                continue;
            }

            output.Append(text, next, opening - next);
            var length = start - opening - 2;
            spans.Add(new(output.Length, length));
            output.Append(text, opening + 2, length);
            next = index + 1;
            opening = -1;
        }
        output.Append(text, next, text.Length - next);
        return new(output.ToString(), spans);
    }
}
