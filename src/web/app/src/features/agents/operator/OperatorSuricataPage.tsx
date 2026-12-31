import translationCatalog from "../../../i18n";
import { useEffect, useRef, useState, type FormEvent } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { personalAgentChatMessages } from "../personal/personalAgentChatMessages";
import { suricataApi as api, type SuricataProfile, type SuricataTurn } from "./suricataApi";
import "../../chats/pages/chats.css";
import "../personal/personalAgentChat.css";

export function OperatorSuricataPage() {
  const { i18n } = useTranslation();
  const copy = personalAgentChatMessages(i18n.resolvedLanguage);
  const [params, setParams] = useSearchParams();
  const id = params.get("request");
  const [profile, setProfile] = useState<SuricataProfile>();
  const [turn, setTurn] = useState<SuricataTurn>();
  const [failed, setFailed] = useState(false);
  const [busy, setBusy] = useState(false);
  const [text, setText] = useState("");
  const [version, setVersion] = useState(0);
  const attempt = useRef<{ text: string; id: string; revision: string } | null>(null);

  useEffect(() => {
    const controller = new AbortController();
    let next: ReturnType<typeof setTimeout>;
    async function read() {
      try {
        const current = await api.profile(controller.signal);
        const result = id ? await api.read(id, controller.signal) : undefined;
        if (controller.signal.aborted) return;
        setProfile(current);
        setTurn(result);
        setFailed(false);
        next = setTimeout(() => { void read(); }, result && ["queued", "claimed"].includes(result.status) ? 1000 : 10000);
      } catch {
        if (controller.signal.aborted) return;
        setProfile(undefined);
        setTurn(undefined);
        setFailed(true);
      }
    }
    void read();
    return () => { controller.abort(); clearTimeout(next); };
  }, [id, version]);

  async function send(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const question = text.trim();
    if (!profile || busy || !question) return;
    const pending = attempt.current?.text === question && attempt.current.revision === profile.revision
      ? attempt.current : { text: question, id: crypto.randomUUID(), revision: profile.revision };
    attempt.current = pending;
    setBusy(true);
    try {
      const accepted = await api.send(question, pending.id, pending.revision);
      setText("");
      attempt.current = null;
      setParams({ request: accepted.id });
    } catch { setFailed(true); }
    finally { setBusy(false); }
  }

  async function cancel() {
    if (!turn || busy) return;
    setBusy(true);
    try { await api.cancel(turn.id); }
    catch { setFailed(true); }
    finally { setBusy(false); setVersion(value => value + 1); }
  }

  const pending = turn && ["queued", "claimed"].includes(turn.status);
  return <div className="chats-page personal-agent-chat">
    <header className="chats-header"><Link to="/administration/machines">{translationCatalog.getFixedT(translationCatalog.language, "common")("embedded.operator1")}</Link><h2>Suricata</h2></header>
    <p>{translationCatalog.getFixedT(translationCatalog.language, "common")("embedded.operator2")}</p>
    {profile && !failed && <p><strong>{profile.nodeName}</strong></p>}
    {profile && !failed && <p><Link to="/administration/machines/suricata/isolated">{translationCatalog.getFixedT(translationCatalog.language, "common")("embedded.operator3")}</Link></p>}
    {profile && !failed && <p><Link to="/administration/machines/suricata/preparation">{translationCatalog.getFixedT(translationCatalog.language, "common")("embedded.operator4")}</Link></p>}
    {failed ? <p role="alert">{copy.readFailed} <button type="button" onClick={() => setVersion(value => value + 1)}>{copy.reload}</button></p>
      : !profile ? <p role="status">{copy.loading}</p> : <section className="chats-conversation" aria-label="Suricata">
        <div className="chats-messages" role="log" aria-live="polite">
          {turn ? <article className="chats-message"><strong>{copy.you}</strong><p>{turn.question}</p>
            {turn.answer ? <><strong>Suricata</strong><p>{turn.answer}</p></>
              : <p role="status">{copy.status[turn.status as keyof typeof copy.status] ?? turn.status}</p>}
            {pending && <button type="button" disabled={busy} onClick={() => { void cancel(); }}>{translationCatalog.getFixedT(translationCatalog.language, "common")("embedded.operator5")}</button>}
          </article> : <p>{copy.empty}</p>}
        </div>
        <form className="personal-agent-composer" onSubmit={event => { void send(event); }}>
          <label htmlFor="suricata-question">{translationCatalog.getFixedT(translationCatalog.language, "common")("embedded.operator6")}</label>
          <textarea id="suricata-question" required maxLength={4000} rows={3} value={text} readOnly={busy}
            onChange={event => setText(event.target.value)} />
          <button type="submit" className="c-button" disabled={busy || !!pending || !text.trim()}>{copy.send}</button>
        </form>
      </section>}
  </div>;
}
