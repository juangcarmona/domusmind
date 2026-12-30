using System.Globalization;
using DomusMind.Application.Features.Chats.Telegram;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramQuestionAndPartsTests
{
    [Fact]
    public void UnicodePartsRespectUtf16LimitAndNeverSplitACompleteGrapheme()
    {
        var body = string.Concat(Enumerable.Repeat("👨‍👩‍👧‍👦a\u0301", 500));
        var parts = TelegramAnswerText.Parts("Solicitante · productor", body);
        Assert.InRange(parts.Count, 2, 4); Assert.All(parts, x => Assert.True(x.Length <= 3500));
        var chunks = parts.Select(x => x.Split('\n', 3)[2]).ToArray();
        Assert.Equal(body, string.Concat(chunks));
        var boundaries = StringInfo.ParseCombiningCharacters(body).ToHashSet(); var offset = 0;
        foreach (var chunk in chunks) { Assert.Contains(offset, boundaries); offset += chunk.Length; }
    }
}
