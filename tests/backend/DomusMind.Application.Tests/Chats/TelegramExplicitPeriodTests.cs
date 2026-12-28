using DomusMind.Application.Features.Chats.Telegram;
namespace DomusMind.Application.Tests.Chats;
public sealed class TelegramExplicitPeriodTests
{
    [Theory]
    [InlineData("tareas de hoy")]
    [InlineData("tareas de mañana")]
    [InlineData("tareas esta semana")]
    [InlineData("tareas próximos 3 días")]
    [InlineData("tareas 2026-12-14")]
    [InlineData("tareas 2026-12-14 a 2026-12-18")]
    [InlineData("tasks today")]
    public void RequestedPeriodExcludesUndatedTasks(string text)
    {
        var q = TelegramQuestion.Parse(text, TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid"), DateTimeOffset.Parse("2026-12-14T03:00:00Z"));
        Assert.Equal("Tasks", q.Capability); Assert.True(q.HasExplicitPeriod);
    }
    [Fact]
    public void GeneralPendingTaskQuestionKeepsTheExplicitlyLabelledUndatedItems()
    {
        var q = TelegramQuestion.Parse("qué tareas pendientes tenemos", TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid"), DateTimeOffset.Parse("2026-12-14T03:00:00Z"));
        Assert.False(q.HasExplicitPeriod); Assert.Equal(30, q.To.DayNumber - q.From.DayNumber);
    }
}
