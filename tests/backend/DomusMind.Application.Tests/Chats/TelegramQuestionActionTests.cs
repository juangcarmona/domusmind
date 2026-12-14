using DomusMind.Application.Features.Chats.Telegram;

namespace DomusMind.Application.Tests.Chats;

public sealed class TelegramQuestionActionTests
{
    [Theory]
    [InlineData("actualiza la lista de compra")]
    [InlineData("mueve el plan de mañana")]
    [InlineData("añádeme pan a la lista")]
    [InlineData("puedes actualizar la tarea")]
    [InlineData("reprograma el evento")]
    [InlineData("anota una tarea para hoy")]
    public void SpanishChangeRequestsAreDirectedToCaptureBeforeAnyReadOrInference(string text)
    {
        var plan = TelegramQuestion.Parse("@fixture_bot " + text, TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid"),
            DateTimeOffset.Parse("2026-12-14T03:00:00Z"));
        Assert.True(plan.IsAction); Assert.False(plan.NeedsInference); Assert.Null(plan.Capability);
    }
}
