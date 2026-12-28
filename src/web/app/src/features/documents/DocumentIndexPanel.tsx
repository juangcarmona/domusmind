import { useEffect, useRef, useState } from "react";
import { useTranslation } from "react-i18next";
import { documentsContentApi, type DocumentContentIndex } from "./documentsContentApi";
import { documentError } from "./documentsApi";

export function DocumentIndexPanel({ familyId, documentId, automatic = false }: { familyId: string; documentId: string; automatic?: boolean }) {
  const { t } = useTranslation("documents");
  const [index, setIndex] = useState<DocumentContentIndex>();
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const acting = useRef(false);

  useEffect(() => {
    const controller = new AbortController();
    documentsContentApi.status(familyId, documentId, controller.signal).then(result => {
      if (!controller.signal.aborted) setIndex(result);
    }).catch(error => {
      if (!controller.signal.aborted) setError(documentError(error));
    });
    return () => controller.abort();
  }, [familyId, documentId, automatic]);

  useEffect(() => {
    if (busy || !index || index.fileRevision === null
      || !(index.state === "pending" || automatic && index.state === "unavailable")) return;
    const controller = new AbortController();
    const { signal } = controller;
    const revision = index.fileRevision;
    let timer: number | undefined;
    let attempts = 0;

    function poll() {
      timer = window.setTimeout(async () => {
        try {
          const result = automatic
            ? await documentsContentApi.status(familyId, documentId, signal)
            : await documentsContentApi.refresh(familyId, documentId, revision, signal);
          if (signal.aborted) return;
          setIndex(result);
          if ((result.state === "pending" || automatic && result.state === "unavailable") && (automatic || ++attempts < 10)) poll();
        } catch (reason) {
          if (!signal.aborted) setError(documentError(reason));
        }
      }, 1_500);
    }

    poll();
    return () => {
      controller.abort();
      window.clearTimeout(timer);
    };
  // eslint-disable-next-line react-hooks/exhaustive-deps -- the effect must not re-run when the omitted dependency changes; owner: juangcarmona; review: 2027-03-31
  }, [busy, index?.state, index?.fileRevision, familyId, documentId, automatic]);

  async function setIndexed(enabled: boolean) {
    if (acting.current) return;
    acting.current = true;
    setBusy(true);
    setError("");
    try {
      setIndex(await documentsContentApi.setIndexed(familyId, documentId, enabled));
    } catch (e) {
      setError(documentError(e));
    } finally {
      acting.current = false;
      setBusy(false);
    }
  }

  return (
    <section className="documents-panel" aria-label={t("index.heading")}>
      <h2>{t("index.heading")}</h2>
      <p>{t(automatic ? "sharing.automatic" : "index.description")}</p>
      {index && <p role="status">{t(`index.state.${index.state}`)}</p>}
      {error && <p className="documents-error" role="alert">{t(error)}</p>}
      {!automatic && index && index.state !== "unavailable" && (
        <div className="documents-actions">
          {index.state !== "ready" && (
            <button type="button" className="btn btn-ghost" disabled={busy} onClick={() => void setIndexed(true)}>
              {t(index.state === "pending" ? "index.check" : index.state === "disabled" ? "index.enable" : "index.refresh")}
            </button>
          )}
          {index.state !== "disabled" && (
            <button type="button" className="btn btn-ghost" disabled={busy} onClick={() => void setIndexed(false)}>
              {t("index.disable")}
            </button>
          )}
        </div>
      )}
    </section>
  );
}
