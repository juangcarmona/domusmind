import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { agentConversationsApi } from "./agentConversationsApi";

export function ChildChatDisclosure({ accepted, onChange }: { accepted?: string; onChange: (revision?: string) => void }) {
  const { t } = useTranslation("agents");
  const [disclosure, setDisclosure] = useState<{ revision: string; text: string }>();
  const [failed, setFailed] = useState(false);
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    void agentConversationsApi.disclosure(controller.signal).then(result => {
      if (!controller.signal.aborted) {
        setDisclosure(result);
        setFailed(false);
      }
    }).catch(() => { if (!controller.signal.aborted) setFailed(true); });
    return () => controller.abort();
  }, [attempt]);

  return <div className="chat-disclosure">
    {failed ? <p role="alert">{t("conversation.disclosureUnavailable")}{" "}
      <button type="button" className="chats-secondary" onClick={() => setAttempt(value => value + 1)}>{t("conversation.retry")}</button>
    </p> : !disclosure ? <p role="status">{t("conversation.loading")}</p> : <>
      <p id="child-chat-disclosure">{disclosure.text}</p>
      <label><input type="checkbox" checked={accepted === disclosure.revision} aria-describedby="child-chat-disclosure"
        onChange={event => onChange(event.target.checked ? disclosure.revision : undefined)} />{t("conversation.disclosureRead")}</label>
    </>}
  </div>;
}
