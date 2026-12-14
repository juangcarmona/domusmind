using System.Globalization;
using DomusMind.Application.Features.Chats.Telegram;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramQuestionAndPartsTests
{
    [Theory]
    [InlineData("qué tenemos hoy", "Agenda")]
    [InlineData("tareas pendientes", "Tasks")]
    [InlineData("qué hay en las listas", "Lists")]
    [InlineData("quién es responsable de las áreas", "Areas")]
    public void SpanishDiacriticsAndMiddleMentionSelectTheExplicitCapability(string text, string expected)
    {
        var parsed = TelegramQuestion.Parse("😀 @fixture_bot " + text, TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid"),
            DateTimeOffset.Parse("2026-12-14T03:00:00Z"));
        Assert.Equal(expected, parsed.Capability); Assert.Null(parsed.Clarification); Assert.False(parsed.IsAction);
    }
    [Fact]
    public void RelativeDatesUseTheExplicitReadZoneAcrossUtcMidnight()
    {
        var parsed = TelegramQuestion.Parse("@fixture_bot agenda de mañana", TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid"),
            DateTimeOffset.Parse("2026-12-14T23:30:00Z"));
        Assert.Equal(new DateOnly(2026, 12, 16), parsed.From); Assert.Equal(parsed.From, parsed.To);
    }
    [Theory]
    [InlineData("agenda 2026-01-01 al 2026-02-01")]
    [InlineData("agenda 2026-02-30")]
    [InlineData("agenda 32 días")]
    [InlineData("agenda 9999-12-31")]
    [InlineData("agenda y listas")]
    [InlineData("tareas completadas")]
    public void UnsupportedOrAmbiguousRequestsAskForClarification(string question)
        => Assert.NotNull(TelegramQuestion.Parse(question, TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid"),
            DateTimeOffset.Parse("2026-12-14T03:00:00Z")).Clarification);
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
