import { useEffect, useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { documentsApi, type DocumentStatus } from "../../documents/documentsApi";

type StorageResult = { familyId: string; status: DocumentStatus | null };

export function FamilyStorageSection({ familyId }: { familyId: string }) {
  const { t } = useTranslation("settings");
  const [result, setResult] = useState<StorageResult | null>(null);
  const [draft, setDraft] = useState<string>();
  const [saving, setSaving] = useState(false);
  const [message, setMessage] = useState<"saved" | "saveError">();

  useEffect(() => {
    const controller = new AbortController();
    documentsApi.status(familyId, controller.signal).then(status => {
      if (!controller.signal.aborted) setResult({ familyId, status });
    }).catch(() => {
      if (!controller.signal.aborted) setResult({ familyId, status: null });
    });
    return () => controller.abort();
  }, [familyId]);

  const current = result?.familyId === familyId ? result : null;
  const status = current?.status;
  const folder = draft ?? status?.familyFilesFolder ?? "";
  const validFolder = folder === "" || /^[a-z0-9][a-z0-9_-]{0,62}$/.test(folder);

  async function saveFolder(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!status || status.familyFilesFolder == null || !validFolder || saving) return;
    setSaving(true);
    setMessage(undefined);
    try {
      await documentsApi.setStorageFolder(familyId, status.familyFilesFolder, folder);
      setResult({ familyId, status: await documentsApi.status(familyId) });
      setDraft(undefined);
      setMessage("saved");
    } catch {
      setMessage("saveError");
      try { setResult({ familyId, status: await documentsApi.status(familyId) }); }
      catch { /* Keep the last known path visible. */ }
    } finally {
      setSaving(false);
    }
  }
  return (
    <section className="settings-section" aria-labelledby="family-storage-title">
      <h2 className="settings-section-title" id="family-storage-title">{t("storage.title")}</h2>
      <div className="settings-field-group">
        <p role="status">{t(!current ? "storage.loading"
          : !status ? "storage.error"
          : status.pdfAvailable ? "storage.available" : "storage.unavailable")}</p>
        {status?.familyFilesPath && (
          <>
            <p>{t("storage.path")} <code className="settings-storage-path">{status.familyFilesPath}</code></p>
            <p><code>common</code>, <code>input</code>, <code>output</code>, <code>users</code></p>
          </>
        )}
        {status?.familyFilesBasePath && status.familyFilesFolder != null ? (
          <form onSubmit={saveFolder} className="settings-form">
            <div className="form-group">
              <label htmlFor="family-storage-folder">{t("storage.folder")}</label>
              <input id="family-storage-folder" className="form-control" value={folder} disabled={saving}
                maxLength={63} onChange={event => { setDraft(event.target.value); setMessage(undefined); }}
                aria-describedby="family-storage-help" aria-invalid={!validFolder} />
              <p id="family-storage-help">{t("storage.folderHelp")} <code className="settings-storage-path">{status.familyFilesBasePath}</code></p>
            </div>
            <button type="submit" className="btn"
              disabled={saving || !validFolder || folder === status.familyFilesFolder}>
              {t(saving ? "storage.saving" : "storage.save")}
            </button>
            {message && <p role={message === "saved" ? "status" : "alert"}>{t(`storage.${message}`)}</p>}
          </form>
        ) : status && <p>{t(status.familyFilesPath ? "storage.deployment" : "storage.defaultVolume")}</p>}
      </div>
    </section>
  );
}
