using DomusMind.Infrastructure.Integrations.Telegram;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramConversationTextTests
{
    [Theory]
    [InlineData("de", "bis der Bot die Gruppe verlässt", "keine Funktion", "100")]
    [InlineData("en", "until the bot leaves the group", "no feature", "100")]
    [InlineData("es", "hasta que el bot salga del grupo", "ninguna función", "100")]
    [InlineData("fr", "jusqu’à ce que le bot quitte le groupe", "aucune fonction", "100")]
    [InlineData("it", "finché il bot non lascia il gruppo", "alcuna funzione", "100")]
    [InlineData("ja", "ボットがグループを退出するまで", "機能はありません", "100")]
    [InlineData("zh", "直到机器人退出群组", "尚无", "100")]
    public void NoticeDisclosesActualRetentionAndUnavailableAccess(
        string language, string retention, string unavailableAccess, string recentLimit)
    {
        var notice = TelegramConversationText.In(language).RetentionNotice;
        Assert.Contains(retention, notice);
        Assert.Contains(unavailableAccess, notice);
        Assert.Contains(recentLimit, notice);
    }
}
