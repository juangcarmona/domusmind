import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { request, requestEmpty, type ApiError } from "../../../api/request";

interface Deletion {
  pairingId: string;
  revision: number;
}

interface History {
  pairingId: string | null;
  revision: number;
  disconnectedConversations: (Deletion & { disconnectedAtUtc: string })[];
  canDelete: boolean;
  managersCanRead: boolean;
  exchanges: { sentAtUtc: string; request: string; answer: string | null }[];
}

export function TelegramHistory({ familyId }: { familyId: string }) {
  const { t } = useTranslation("agents");
  const path = `/api/families/${familyId}/telegram/history`;
  const [history, setHistory] = useState<History>();
  const [status, setStatus] = useState<"loading" | "unavailable" | "failed" | "deleting" | "deleted" | "deleteFailed">("loading");

  useEffect(() => {
    let current = true;
    void request<History>(path).then(value => {
      if (current) setHistory(value);
    }).catch((error: ApiError) => {
      if (current) setStatus(error.status === 404 ? "unavailable" : "failed");
    });
    return () => { current = false; };
  }, [path]);

  async function remove(target: Deletion) {
    if (!history || !window.confirm(t("telegramHistory.confirm"))) return;
    setStatus("deleting");
    try {
      await requestEmpty(`${path}/${target.pairingId}/${target.revision}`, { method: "DELETE" });
      setStatus("deleted");
    } catch {
      setStatus("deleteFailed");
    }
    setHistory(undefined);
  }

  return <section className="chats-conversation telegram-history" aria-label="Telegram">
    {!history ? <p role={status === "failed" || status === "deleteFailed" ? "alert" : "status"}>
      {t(`telegramHistory.${status}`)}
    </p> : <>
      <header>
        <h2>Telegram</h2>
        {history.managersCanRead && <p>{t("telegramHistory.managers")}</p>}
        {history.canDelete && history.pairingId && <button type="button" className="chats-secondary" disabled={status === "deleting"}
          onClick={() => remove({ pairingId: history.pairingId!, revision: history.revision })}>{t("telegramHistory.remove")}</button>}
        {history.disconnectedConversations.map(item => <div key={item.pairingId}>
          <p>{t("telegramHistory.disconnected")} <time dateTime={item.disconnectedAtUtc}>
            {new Date(item.disconnectedAtUtc).toLocaleString()}
          </time></p>
          <button type="button" className="chats-secondary" disabled={status === "deleting"}
            onClick={() => remove(item)}>{t("telegramHistory.remove")}</button>
        </div>)}
      </header>
      <div className="chats-messages">
        {history.pairingId && !history.exchanges.length && <p>{t("telegramHistory.empty")}</p>}
        {history.exchanges.map((exchange, index) => <article key={index}>
          <div className="chats-message">
            <time dateTime={exchange.sentAtUtc}>{new Date(exchange.sentAtUtc).toLocaleString()}</time>
            <p>{exchange.request}</p>
          </div>
          {exchange.answer && <div className="chats-message assistant">
            <strong>DomusMind</strong>
            <p>{exchange.answer}</p>
          </div>}
        </article>)}
      </div>
    </>}
  </section>;
}
