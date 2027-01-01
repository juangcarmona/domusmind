import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { request, requestEmpty, type ApiError } from "../../../api/request";

interface History {
  pairingId: string;
  generation: number;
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

  async function remove() {
    if (!history || !window.confirm(t("telegramHistory.confirm"))) return;
    setStatus("deleting");
    try {
      await requestEmpty(`${path}/${history.pairingId}/${history.generation}`, { method: "DELETE" });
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
        {history.canDelete && <button type="button" className="chats-secondary" disabled={status === "deleting"}
          onClick={remove}>{t("telegramHistory.remove")}</button>}
      </header>
      <div className="chats-messages">
        {!history.exchanges.length && <p>{t("telegramHistory.empty")}</p>}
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
