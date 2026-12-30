import { useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { renameFamilyAgent } from "./agentsApi";

export function FamilyAgentNameEditor({ id, name, typeName, onSaved }: {
  id: string;
  name?: string | null;
  typeName: string;
  onSaved: (name: string | null) => void;
}) {
  const { t } = useTranslation("agents");
  const [text, setText] = useState(name ?? "");
  const [sending, setSending] = useState(false);
  const [failed, setFailed] = useState(false);
  const [saved, setSaved] = useState(false);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setSending(true);
    setFailed(false);
    setSaved(false);
    const displayName = text.trim() || null;
    try {
      await renameFamilyAgent(id, displayName);
      setText(displayName ?? "");
      onSaved(displayName);
      setSaved(true);
    } catch {
      setFailed(true);
    } finally {
      setSending(false);
    }
  }

  return <form className="agent-name-form" onSubmit={event => { void submit(event); }}>
    <label>{t("familyAgentName")}
      <input value={text} placeholder={typeName} maxLength={80}
        onChange={event => { setText(event.currentTarget.value); setSaved(false); }} />
    </label>
    <button className="c-button" type="submit" disabled={sending || (text.trim() || null) === (name ?? null)}>{t("saveFamilyAgentName")}</button>
    {saved && <p role="status">{t("familyAgentNameSaved")}</p>}
    {failed && <p role="alert">{t("familyAgentNameFailed")}</p>}
  </form>;
}
