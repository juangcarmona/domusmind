import { useEffect, useRef, useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { request } from "../../api/request";
import { documentError, type HouseholdDocument } from "./documentsApi";

export interface DocumentSynopsis {
  state: string;
  text: string | null;
  source: "automatic" | "manual";
  fileRevision: number;
  version: number;
  generatedAtUtc: string | null;
}

export function DocumentSynopsisPanel({ familyId, document }: { familyId: string; document: HouseholdDocument }) {
  const { t } = useTranslation("documents");
  const [synopsis, setSynopsis] = useState<DocumentSynopsis>();
  const [editing, setEditing] = useState(false);
  const [draft, setDraft] = useState("");
  const [editingVersion, setEditingVersion] = useState(0);
  const [error, setError] = useState("");
  const [saving, setSaving] = useState(false);
  const [reload, setReload] = useState(0);
  const mounted = useRef(true);
  const endpoint = `/api/families/${familyId}/documents/${document.id}/synopsis`;

  useEffect(() => {
    mounted.current = true;
    const controller = new AbortController();
    let timer: ReturnType<typeof setTimeout> | undefined;
    let attempts = 0;
    async function load() {
      try {
        const value = await request<DocumentSynopsis>(endpoint, { signal: controller.signal });
        if (controller.signal.aborted) return;
        if (value.fileRevision !== document.revision) { setSynopsis(undefined); setError("errors.changed"); return; }
        setSynopsis(current => current && current.version > value.version ? current : value);
        setError("");
        if (["pending", "processing", "unavailable"].includes(value.state) && ++attempts < 40)
          timer = setTimeout(() => { void load(); }, 5000);
      } catch (e) {
        if (!controller.signal.aborted) {
          setSynopsis(undefined);
          setError(documentError(e));
          const status = (e as { status?: number }).status;
          if (status === 403 || status === 404) { setEditing(false); setDraft(""); }
        }
      }
    }
    void load();
    return () => { mounted.current = false; controller.abort(); clearTimeout(timer); };
  }, [endpoint, document.revision, reload]);

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (saving || !synopsis) return;
    setSaving(true);
    setError("");
    try {
      const saved = await request<DocumentSynopsis>(endpoint, { method: "PUT", body: JSON.stringify({
        fileRevision: document.revision, expectedDocumentVersion: document.version,
        expectedSynopsisVersion: editingVersion, text: draft.trim(),
      }) });
      if (mounted.current) { setSynopsis(saved); setEditing(false); }
    } catch (e) {
      if (mounted.current) setError(documentError(e));
    } finally { if (mounted.current) setSaving(false); }
  }

  return <section className="documents-panel">
    <h2>{t("synopsis.heading")}</h2>
    {synopsis?.text && !editing && <p>{synopsis.text}</p>}
    {synopsis && !editing && <small>{t(`synopsis.${synopsis.text ? synopsis.source :
      ["pending", "processing"].includes(synopsis.state) ? "pending" : "unavailable"}`)}</small>}
    {!synopsis && !error && <p role="status">{t("loading")}</p>}
    {error && <p className="documents-error" role="alert">{t(error)}</p>}
    {document.canManage && synopsis && !editing && <div className="documents-actions">
      <button type="button" className="btn btn-ghost" onClick={() => { setDraft(synopsis.text ?? ""); setEditingVersion(synopsis.version); setEditing(true); }}>{t("synopsis.edit")}</button>
    </div>}
    {editing && <form onSubmit={event => { void save(event); }}>
      <fieldset disabled={saving}>
        <label>{t("synopsis.heading")}<textarea value={draft} onChange={event => setDraft(event.target.value)} maxLength={240} required rows={3} /></label>
        <small>{t("synopsis.editHelp")}</small>
        <div className="documents-actions">
          <button type="submit" className="btn" disabled={!draft.trim()}>{t("synopsis.save")}</button>
          <button type="button" className="btn btn-ghost" onClick={() => setEditing(false)}>{t("synopsis.cancel")}</button>
        </div>
      </fieldset>
    </form>}
    {!editing && <div className="documents-actions"><button type="button" className="btn btn-ghost" onClick={() => setReload(value => value + 1)}>{t("reload")}</button></div>}
  </section>;
}
