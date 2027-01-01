namespace DomusMind.Infrastructure.Integrations.Telegram;

internal sealed record TelegramConversationText(string RetentionNotice, string UsedRecentMessages,
    string ReplacedOfferUnavailable, string ActionUnavailable)
{
    internal static TelegramConversationText In(string? language) => language switch
    {
        "de" => new("""
            DomusMind speichert Anfragen an den Bot und seine Antworten, bis der Bot die Gruppe verlässt. Dann wird dieser Verlauf aus DomusMind gelöscht. Derzeit gibt es in DomusMind keine Funktion, mit der Teilnehmende oder Haushaltsverwalter diesen gespeicherten Verlauf ansehen oder löschen können.
            DomusMind speichert auch die letzten 100 Textnachrichten der Gruppe, selbst wenn sie nicht an den Bot gerichtet sind. Ältere Nachrichten fallen aus dieser Liste. Wenn jemand beitritt, wird sie geleert. Bei fehlendem Kontext darf der Assistent sie in dieser Unterhaltung nachlesen.
            Das eingerichtete lokale Modell erhält die Anfrage und den benötigten Kontext. Telegram behält nach seinen eigenen Regeln eine Kopie. Um dort eine Nachricht zu entfernen, wähle in Telegram „Löschen“.
            """, "Ich habe die neuesten Nachrichten nachgelesen.", "Das frühere Angebot ist nicht mehr verfügbar.",
            "Ich konnte diese Aktion nicht vorbereiten."),
        "es" => new("""
            DomusMind conserva lo que se pide al bot y sus respuestas hasta que el bot salga del grupo. Entonces se borra ese historial de DomusMind. Por ahora, DomusMind no ofrece ninguna función para que los participantes o los gestores consulten o borren ese historial guardado.
            También conserva los últimos 100 mensajes de texto del grupo, incluso si no van dirigidos al bot. Se descartan los más antiguos y se vacían al entrar alguien. El agente puede consultarlos aquí cuando le falte contexto.
            El modelo local configurado recibe la petición y el contexto necesario. Telegram conserva su propia copia según su política. Para borrar allí un mensaje, usa Eliminar en Telegram.
            """, "Consulté los mensajes recientes.", "La propuesta anterior ya no está disponible.",
            "No pude preparar esa acción."),
        "fr" => new("""
            DomusMind conserve les demandes adressées au bot et ses réponses jusqu’à ce que le bot quitte le groupe. Cet historique est alors supprimé de DomusMind. Pour le moment, DomusMind ne propose aucune fonction permettant aux participants ou aux gestionnaires du foyer de consulter ou de supprimer cet historique enregistré.
            DomusMind conserve aussi les 100 derniers messages texte du groupe, même ceux qui ne sont pas adressés au bot. Les plus anciens sortent de la liste, qui est vidée lorsqu’une personne rejoint le groupe. L’agent peut la consulter dans cette conversation s’il lui manque du contexte.
            Le modèle local configuré reçoit la demande et le contexte nécessaire. Telegram conserve sa propre copie selon ses règles. Pour y effacer un message, utilise Supprimer dans Telegram.
            """, "J’ai consulté les messages récents.", "La proposition précédente n’est plus disponible.",
            "Je n’ai pas pu préparer cette action."),
        "it" => new("""
            DomusMind conserva le richieste al bot e le sue risposte finché il bot non lascia il gruppo. A quel punto la cronologia viene eliminata da DomusMind. Al momento, DomusMind non offre alcuna funzione che permetta ai partecipanti o ai responsabili del nucleo familiare di consultare o eliminare questa cronologia salvata.
            DomusMind conserva anche gli ultimi 100 messaggi di testo del gruppo, compresi quelli non rivolti al bot. I più vecchi vengono rimossi e la lista viene svuotata quando entra qualcuno. L’agente può consultarla in questa conversazione se gli manca il contesto.
            Il modello locale configurato riceve la richiesta e il contesto necessario. Telegram conserva una propria copia secondo le sue regole. Per cancellare un messaggio da Telegram, usa Elimina al suo interno.
            """, "Ho consultato i messaggi recenti.", "La proposta precedente non è più disponibile.",
            "Non ho potuto preparare questa azione."),
        "ja" => new("""
            DomusMind は、ボットがグループを退出するまで、ボットへの依頼とその返信を保存します。退出すると、この履歴は DomusMind から削除されます。現在、参加者や世帯の管理者がこの保存済み履歴を閲覧したり削除したりする機能はありません。
            ボット宛てでないものも含め、グループの直近 100 件のテキストメッセージを保存します。古いメッセージは順に削除され、新しい参加者が加わると一覧は空になります。文脈が足りないとき、エージェントはこのチャット内で一覧を参照できます。
            設定されたローカルモデルに、依頼と必要な文脈が送られます。Telegram は独自の方針に従ってメッセージのコピーを保持します。Telegram 側のメッセージを消すには、Telegram で「削除」を選んでください。
            """, "最近のメッセージを参照しました。", "前の提案はもう利用できません。",
            "この操作を準備できませんでした。"),
        "zh" => new("""
            DomusMind 会保留发给机器人的请求和机器人的回复，直到机器人退出群组。届时，这些历史记录会从 DomusMind 中删除。目前，DomusMind 尚无供参与者或家庭管理员查看或删除这些已保存历史记录的功能。
            DomusMind 还会保留群里最近的 100 条文本消息，包括未发给机器人的消息。更早的消息会从列表中移除，有新成员加入时会清空列表。缺少上下文时，代理可以在本会话中查阅这些消息。
            已配置的本地模型会收到请求和必要的上下文。Telegram 会按照自己的政策保留副本。如需删除 Telegram 上的消息，请在 Telegram 中选择“删除”。
            """, "我查阅了最近的消息。", "先前的提议已不可用。",
            "无法准备这项操作。"),
        _ => new("""
            DomusMind keeps requests to the bot and its replies until the bot leaves the group. That history is then deleted from DomusMind. Currently, DomusMind has no feature for participants or household managers to view or delete that stored history.
            DomusMind also keeps the group's last 100 text messages, including messages sent to other people. Older messages drop off the list, which is cleared when someone joins. The agent can consult it in this conversation when it needs context.
            The configured local model receives the request and the context it needs. Telegram keeps its own copy under its policy. To erase a message there, use Delete in Telegram.
            """, "I checked recent messages.", "The earlier offer is no longer available.",
            "I couldn’t prepare that action."),
    };
}
