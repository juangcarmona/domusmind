namespace DomusMind.Infrastructure.Integrations.Telegram;

internal sealed record TelegramConversationText(string RetentionNotice, string UsedRecentMessages,
    string ReplacedOfferUnavailable, string ActionUnavailable)
{
    internal static TelegramConversationText In(string? language) => language switch
    {
        "de" => new("""
            DomusMind speichert Anfragen an den Bot und seine Antworten, bis der Verlauf gelöscht wird oder der Bot die Gruppe verlässt. In Chats sehen Teilnehmende den Verlauf ab ihrem Beitritt. Wenn ein Kind dabei ist, können Haushaltsverwalter ab seinem Beitritt mitlesen. Erwachsene Teilnehmende können den Verlauf und die letzten Nachrichten für alle löschen. Sind nur Kinder dabei, können das die Haushaltsverwalter.
            DomusMind speichert auch die letzten 100 Textnachrichten der Gruppe, selbst wenn sie nicht an den Bot gerichtet sind. Ältere Nachrichten fallen aus dieser Liste. Wenn jemand beitritt, wird sie geleert. Bei fehlendem Kontext darf der Assistent sie in dieser Unterhaltung nachlesen.
            Das eingerichtete lokale Modell erhält die Anfrage und den benötigten Kontext. Telegram behält nach seinen eigenen Regeln eine Kopie. Um dort eine Nachricht zu entfernen, wähle in Telegram „Löschen“.
            """, "Ich habe die neuesten Nachrichten nachgelesen.", "Das frühere Angebot ist nicht mehr verfügbar.",
            "Ich konnte diese Aktion nicht vorbereiten."),
        "es" => new("""
            DomusMind conserva lo que se pide al bot y sus respuestas hasta que se borre el historial o el bot salga del grupo. En Chats, cada participante puede leerlo desde que entró. Si participa un menor, los gestores pueden leerlo desde que entró el menor. Los adultos del grupo pueden borrar el historial y los mensajes recientes para todos. Si solo hay menores, pueden hacerlo los gestores.
            También conserva los últimos 100 mensajes de texto del grupo, incluso si no van dirigidos al bot. Se descartan los más antiguos y se vacían al entrar alguien. El agente puede consultarlos aquí cuando le falte contexto.
            El modelo local configurado recibe la petición y el contexto necesario. Telegram conserva su propia copia según su política. Para borrar allí un mensaje, usa Eliminar en Telegram.
            """, "Consulté los mensajes recientes.", "La propuesta anterior ya no está disponible.",
            "No pude preparar esa acción."),
        "fr" => new("""
            DomusMind conserve les demandes au bot et ses réponses jusqu’à la suppression de l’historique ou au départ du bot. Dans Chats, chaque participant peut lire l’historique depuis son arrivée. Si un enfant participe, les gestionnaires du foyer peuvent le lire depuis son arrivée. Les adultes du groupe peuvent supprimer l’historique et les messages récents pour tous. Si seuls des enfants participent, les gestionnaires peuvent le faire.
            DomusMind conserve aussi les 100 derniers messages texte du groupe, même ceux qui ne sont pas adressés au bot. Les plus anciens sortent de la liste, qui est vidée lorsqu’une personne rejoint le groupe. L’agent peut la consulter dans cette conversation s’il lui manque du contexte.
            Le modèle local configuré reçoit la demande et le contexte nécessaire. Telegram conserve sa propre copie selon ses règles. Pour y effacer un message, utilise Supprimer dans Telegram.
            """, "J’ai consulté les messages récents.", "La proposition précédente n’est plus disponible.",
            "Je n’ai pas pu préparer cette action."),
        "it" => new("""
            DomusMind conserva le richieste al bot e le sue risposte finché la cronologia non viene eliminata o il bot lascia il gruppo. In Chats ogni partecipante può leggere la cronologia dal suo ingresso. Se partecipa un minore, i responsabili del nucleo familiare possono leggerla dal suo ingresso. Gli adulti del gruppo possono eliminare la cronologia e i messaggi recenti per tutti. Se partecipano solo minori, possono farlo i responsabili.
            DomusMind conserva anche gli ultimi 100 messaggi di testo del gruppo, compresi quelli non rivolti al bot. I più vecchi vengono rimossi e la lista viene svuotata quando entra qualcuno. L’agente può consultarla in questa conversazione se gli manca il contesto.
            Il modello locale configurato riceve la richiesta e il contesto necessario. Telegram conserva una propria copia secondo le sue regole. Per cancellare un messaggio da Telegram, usa Elimina al suo interno.
            """, "Ho consultato i messaggi recenti.", "La proposta precedente non è più disponibile.",
            "Non ho potuto preparare questa azione."),
        "ja" => new("""
            DomusMind は、履歴が削除されるかボットがグループを退出するまで、ボットへの依頼と返信を保存します。参加者は Chats で参加時点からの履歴を読めます。子どもが参加している場合、世帯の管理者はその子の参加時点からの履歴を読めます。参加している大人は全員分の履歴と最近のメッセージを削除できます。参加者が子どもだけの場合は管理者が削除できます。
            ボット宛てでないものも含め、グループの直近 100 件のテキストメッセージを保存します。古いメッセージは順に削除され、新しい参加者が加わると一覧は空になります。文脈が足りないとき、エージェントはこのチャット内で一覧を参照できます。
            設定されたローカルモデルに、依頼と必要な文脈が送られます。Telegram は独自の方針に従ってメッセージのコピーを保持します。Telegram 側のメッセージを消すには、Telegram で「削除」を選んでください。
            """, "最近のメッセージを参照しました。", "前の提案はもう利用できません。",
            "この操作を準備できませんでした。"),
        "zh" => new("""
            DomusMind 会保留发给机器人的请求和回复，直到历史记录被删除或机器人退出群组。参与者可在 Chats 中查看自己加入后的记录。若有儿童参与，家庭管理员可查看该儿童加入后的记录。群内的成年人可以为所有人删除历史记录和最近的消息。如果只有儿童参与，则由家庭管理员删除。
            DomusMind 还会保留群里最近的 100 条文本消息，包括未发给机器人的消息。更早的消息会从列表中移除，有新成员加入时会清空列表。缺少上下文时，代理可以在本会话中查阅这些消息。
            已配置的本地模型会收到请求和必要的上下文。Telegram 会按照自己的政策保留副本。如需删除 Telegram 上的消息，请在 Telegram 中选择“删除”。
            """, "我查阅了最近的消息。", "先前的提议已不可用。",
            "无法准备这项操作。"),
        _ => new("""
            DomusMind keeps requests to the bot and its replies until the history is deleted or the bot leaves the group. Participants can read the history in Chats from when they joined. If a child takes part, household managers can read it from when the child joined. Adults in the group can delete the history and recent messages for everyone. If only children take part, household managers can do this.
            DomusMind also keeps the group's last 100 text messages, including messages sent to other people. Older messages drop off the list, which is cleared when someone joins. The agent can consult it in this conversation when it needs context.
            The configured local model receives the request and the context it needs. Telegram keeps its own copy under its policy. To erase a message there, use Delete in Telegram.
            """, "I checked recent messages.", "The earlier offer is no longer available.",
            "I couldn’t prepare that action."),
    };
}
