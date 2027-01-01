using System.Globalization;

namespace DomusMind.Infrastructure.Integrations.Telegram;

internal sealed record PlanText(string Culture, string Yes, string No, string Activate, string Manager,
    string Which, string More, string Missing, string Adult, string Unavailable, string EndNeeded, string Changed,
    string Cancel, string Move, string Moved, string Cancelled, string Declined, string Agenda, string Household,
    string Conflict, string Deferred, string Wait, string Policy)
{
    internal static PlanText In(string? language) => language?.Split('-', '_')[0].ToLowerInvariant() switch
    {
        "fr" => new("fr-FR", "Oui", "Non", "Oui, activer et confirmer", "Un responsable du foyer doit autoriser cette action.",
            "Quel rendez-vous ?", "Quel rendez-vous ? Précisez le jour et l’heure.", "Quel est le titre dans l’agenda ?",
            "Vous pouvez seulement modifier vos propres rendez-vous. Un adulte peut le faire.", "Ce rendez-vous n’est plus disponible.",
            "Quelle est l’heure de fin ?", "Le rendez-vous a changé. Je n’ai rien modifié.",
            "Voulez-vous vraiment annuler {0} ?", "Déplacer {0} au {1} ?", "J’ai déplacé {0} au {1}.", "J’ai annulé {0}.",
            "Aucun changement.", "Ouvrir l’agenda", "tout le foyer", "Conflit avec", "J’aviserai le groupe après les heures de silence.",
            "Modification enregistrée. Le groupe sera averti après les heures de silence.",
            "Les membres liés pourront créer des listes de courses, ajouter, retirer et cocher des produits, et créer, déplacer ou annuler des rendez-vous. Les achats sont immédiats et réversibles. Chaque changement de rendez-vous exige une confirmation."),
        "de" => new("de-DE", "Ja", "Nein", "Ja, aktivieren und bestätigen", "Eine Person mit Verwaltungsrechten muss diese Aktion erlauben.",
            "Welcher Termin?", "Welcher Termin? Bitte Tag und Uhrzeit angeben.", "Wie lautet der Titel im Kalender?",
            "Du darfst nur deine eigenen Termine ändern. Ein Erwachsener kann das übernehmen.", "Dieser Termin ist nicht mehr verfügbar.",
            "Wann endet der Termin?", "Der Termin hat sich geändert. Ich habe nichts geändert.",
            "Möchtest du {0} wirklich absagen?", "{0} auf {1} verschieben?", "Ich habe {0} auf {1} verschoben.", "Ich habe {0} abgesagt.",
            "Keine Änderung.", "Kalender öffnen", "ganzer Haushalt", "Überschneidung mit", "Ich informiere die Gruppe nach der Ruhezeit.",
            "Änderung gespeichert. Die Gruppe wird nach der Ruhezeit informiert.",
            "Verknüpfte Mitglieder dürfen Einkaufslisten erstellen, Produkte hinzufügen, entfernen und abhaken sowie Termine erstellen, verschieben oder absagen. Einkäufe werden sofort geändert und können rückgängig gemacht werden. Terminänderungen müssen bestätigt werden."),
        "it" => new("it-IT", "Sì", "No", "Sì, attiva e conferma", "Un responsabile della famiglia deve autorizzare questa azione.",
            "Quale appuntamento?", "Quale appuntamento? Indica il giorno e l’ora.", "Qual è il titolo nell’agenda?",
            "Puoi modificare solo gli appuntamenti che hai creato per te. Può farlo un adulto.", "Questo appuntamento non è più disponibile.",
            "A che ora finisce?", "L’appuntamento è cambiato. Non ho modificato nulla.",
            "Vuoi davvero annullare {0}?", "Sposto {0} al {1}?", "Ho spostato {0} al {1}.", "Ho annullato {0}.",
            "Nessuna modifica.", "Apri agenda", "tutta la famiglia", "Sovrapposizione con", "Avviserò il gruppo dopo le ore di silenzio.",
            "Modifica salvata. Avviserò il gruppo dopo le ore di silenzio.",
            "I membri collegati potranno creare liste della spesa, aggiungere, togliere e spuntare prodotti e creare, spostare o annullare appuntamenti. Le modifiche alla spesa sono immediate e reversibili. Ogni modifica agli appuntamenti richiede conferma."),
        "ja" => new("ja-JP", "はい", "いいえ", "はい、有効にして確認", "世帯の管理者による許可が必要です。",
            "どの予定ですか？", "どの予定ですか？日付と時刻を教えてください。", "予定表のタイトルを教えてください。",
            "自分のために作成した予定だけを変更できます。大人に依頼してください。", "この予定は利用できません。",
            "終了時刻は何時ですか？", "予定が変更されています。変更は行いませんでした。",
            "{0}をキャンセルしますか？", "{0}を{1}に変更しますか？", "{0}を{1}に変更しました。", "{0}をキャンセルしました。",
            "変更はありません。", "予定表を開く", "世帯全員", "重複する予定", "通知を控える時間が終わったらグループに知らせます。",
            "変更を保存しました。通知を控える時間が終わったらグループに知らせます。",
            "連携済みのメンバーは買い物リストの作成、商品の追加・削除・購入済みの記録、予定の作成・変更・キャンセルができます。買い物の変更はすぐに反映され、元に戻せます。予定の変更には確認が必要です。"),
        "zh" => new("zh-CN", "是", "否", "是，启用并确认", "家庭管理员需要先授权此操作。",
            "是哪项计划？", "是哪项计划？请说明日期和时间。", "日程中的标题是什么？",
            "你只能更改自己为自己创建的计划。成人可以代为处理。", "这项计划已不可用。",
            "几点结束？", "计划已变更。我没有进行修改。",
            "确定取消{0}吗？", "将{0}移至{1}吗？", "已将{0}移至{1}。", "已取消{0}。",
            "未作更改。", "打开日程", "全家", "时间冲突", "静默时段结束后我会通知群组。",
            "已保存更改。静默时段结束后我会通知群组。",
            "已关联的成员可以创建购物清单、添加、删除和勾选商品，以及创建、移动或取消计划。购物更改立即生效并可撤销。计划更改需要确认。"),
        "es" => new("es-ES", "Sí", "No", "Sí, activar y confirmar", "Una persona gestora debe autorizar esta acción.",
            "¿Cuál de estos planes?", "¿Cuál de esos planes? Indica el día y la hora.", "¿Cuál es su título en la Agenda?",
            "Solo puedes cambiar los planes que creaste para ti. Una persona adulta puede hacerlo.", "El plan ya no está disponible.",
            "¿A qué hora termina?", "El plan cambió. No he hecho ningún cambio.",
            "¿Seguro que quieres cancelar {0}?", "¿Muevo {0} al {1}?", "Moví {0} al {1}.", "Cancelé {0}.",
            "Cancelado.", "Abrir Agenda", "todo el hogar", "Coincide con", "Avisaré al grupo al terminar las horas de silencio.",
            "Cambio guardado. Avisaré al grupo al terminar las horas de silencio.",
            "La autorización del grupo permitirá a los miembros vinculados crear listas de compra, añadir productos, quitarlos, marcarlos como comprados y añadir, mover o cancelar planes. Los adultos pueden planificar para cualquiera y los niños solo para sí mismos. La compra se cambia al momento y se puede deshacer. Los cambios de planes se confirman antes."),
        _ => new("en-GB", "Yes", "No", "Yes, enable and confirm", "A household manager must allow this action first.",
            "Which Plan?", "Which Plan? Please give the day and time.", "What is its title in the Agenda?",
            "You can only change Plans you created for yourself. An adult can do this.", "This Plan is no longer available.",
            "When does it end?", "The Plan changed. I made no changes.",
            "Are you sure you want to cancel {0}?", "Move {0} to {1}?", "I moved {0} to {1}.", "I cancelled {0}.",
            "No changes made.", "Open Agenda", "whole household", "Overlaps with", "I’ll tell the group after quiet hours.",
            "Change saved. I’ll tell the group after quiet hours.",
            "Linked members can create shopping lists, add, remove and check off products, and create, move or cancel Plans. Shopping changes are immediate and reversible. Plan changes require confirmation."),
    };

    internal string Busy => Culture switch
    {
        "fr-FR" => "Occupé", "de-DE" => "Belegt", "it-IT" => "Occupato", "ja-JP" => "予定あり",
        "zh-CN" => "忙碌", "es-ES" => "Ocupado", _ => "Busy",
    };

    internal string Expired => Culture switch
    {
        "fr-FR" => "Cette proposition a expiré. Je n’ai rien changé. Vous pouvez la demander à nouveau.",
        "de-DE" => "Dieser Vorschlag ist abgelaufen. Ich habe nichts geändert. Du kannst erneut danach fragen.",
        "it-IT" => "La proposta è scaduta. Non ho modificato nulla. Puoi chiederlo di nuovo.",
        "ja-JP" => "この提案は期限切れです。変更はありません。もう一度依頼してください。",
        "zh-CN" => "此提议已过期，未作任何更改。你可以重新提出请求。",
        "es-ES" => "Esta propuesta ha caducado y no he cambiado nada. Si aún la quieres, pídemela otra vez.",
        _ => "This offer has expired. I made no changes. You can ask again.",
    };

    internal string? Decision(string text)
    {
        var reply = text.Trim();
        if (reply.Equals(Yes, StringComparison.OrdinalIgnoreCase) || Culture == "es-ES" && reply.Equals("si", StringComparison.OrdinalIgnoreCase))
            return "accept";
        return reply.Equals(No, StringComparison.OrdinalIgnoreCase) ? "cancel" : null;
    }

    internal string Schedule(DateOnly date, TimeOnly? time, DateOnly? endDate = null, TimeOnly? endTime = null)
    {
        var culture = CultureInfo.GetCultureInfo(Culture);
        string At(DateOnly day, TimeOnly? hour) => day.ToString("D", culture) + (hour is { } at ? $" {at:HH:mm}" : "");
        return At(date, time) + (endDate is { } end ? " – " + At(end, endTime) : "");
    }
}
