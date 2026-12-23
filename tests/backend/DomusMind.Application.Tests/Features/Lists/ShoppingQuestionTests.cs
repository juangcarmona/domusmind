using DomusMind.Application.Features.Chats.Telegram;

namespace DomusMind.Application.Tests.Features.Lists;

public sealed class ShoppingQuestionTests
{
    [Theory]
    [InlineData("¿Qué falta por comprar?", true)]
    [InlineData("¿Qué tenemos pendiente de comprar?", true)]
    [InlineData("¿Qué compras tenemos pendientes?", true)]
    [InlineData("¿Qué hay en la lista de la compra?", false)]
    public void SpanishShoppingQuestionsUseLists(string text, bool pending)
    {
        var question = TelegramQuestion.Parse($"@herd_carmona_bot {text}",
            TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid"),
            new DateTimeOffset(2026, 12, 21, 18, 0, 0, TimeSpan.Zero));

        Assert.Equal("Lists", question.Capability);
        Assert.Equal(pending, question.PendingShopping);
        Assert.False(question.NeedsInference);
    }
}
