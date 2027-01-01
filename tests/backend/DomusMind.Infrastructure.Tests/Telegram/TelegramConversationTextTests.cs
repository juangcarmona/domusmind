using DomusMind.Infrastructure.Integrations.Telegram;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramConversationTextTests
{
    [Theory]
    [InlineData("de", "löschen", "Haushaltsverwalter")]
    [InlineData("en", "delete", "household managers")]
    [InlineData("es", "borrar", "gestores")]
    [InlineData("fr", "supprimer", "gestionnaires")]
    [InlineData("it", "eliminare", "responsabili")]
    [InlineData("ja", "削除", "管理者")]
    [InlineData("zh", "删除", "管理员")]
    public void NoticeExplainsHistoryAndManagerAccess(string language, string deletion, string managers)
    {
        var notice = TelegramConversationText.In(language).RetentionNotice;
        Assert.Contains("Chats", notice);
        Assert.Contains(deletion, notice);
        Assert.Contains(managers, notice);
        Assert.Contains("100", notice);
    }
}
