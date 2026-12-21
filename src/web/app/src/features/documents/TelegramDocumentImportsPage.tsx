import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { Link } from "react-router-dom";
import { useAppSelector } from "../../store/hooks";
import { documentError } from "./documentsApi";
import { telegramDocumentImportsApi, type TelegramDocumentActivity } from "./telegramDocumentImportsApi";
import "./documents.css";

export function TelegramDocumentImportsPage() {
  const { t, i18n } = useTranslation("documents");
  const familyId = useAppSelector(state => state.household.family?.familyId);
  const [result, setResult] = useState<{ available: boolean; botUsername: string | null; imports: TelegramDocumentActivity[] }>();
  const [error, setError] = useState("");
  const [refresh, setRefresh] = useState(0);

  useEffect(() => {
    if (!familyId) return;
    const controller = new AbortController();
    telegramDocumentImportsApi.activity(familyId, controller.signal).then(result => {
      if (!controller.signal.aborted) setResult(result);
    }).catch(error => {
      if (!controller.signal.aborted) setError(documentError(error));
    });
    return () => controller.abort();
  }, [familyId, refresh]);

  return (
    <section className="documents-page">
      <Link to="/documents">{t("back")}</Link>
      <h1>{t("telegramImport.heading")}</h1>
      {error && <p className="documents-error" role="alert">{t(error)}</p>}
      {!result && !error && <p role="status">{t("loading")}</p>}
      {result?.available === false && <p>{t("telegramImport.disabled")}</p>}
      {result?.available && <>
        <p>{t("telegramImport.instructions")}</p>
        {result.botUsername && (
          <ul>
            <li><code>@{result.botUsername} guarda para la familia: Menú enero</code></li>
            <li><code>@{result.botUsername} guarda en privado: Contrato</code></li>
            <li><code>@{result.botUsername} guarda y permite buscar para la familia: Menú enero</code></li>
          </ul>
        )}
        <button type="button" className="btn btn-ghost" onClick={() => {
          setResult(undefined);
          setError("");
          setRefresh(value => value + 1);
        }}>{t("reload")}</button>
        {result.imports.length === 0 && <p>{t("telegramImport.empty")}</p>}
        {result.imports.map((intent, index) => (
          <article className="documents-panel" key={`${intent.capturedAtUtc}-${index}`}>
            <h2>{t(intent.documentId ? "telegramImport.stored" : "telegramImport.request")}</h2>
            <time dateTime={intent.capturedAtUtc}>
              {new Intl.DateTimeFormat(i18n.language, { dateStyle: "medium", timeStyle: "short" })
                .format(new Date(intent.capturedAtUtc))}
            </time>
            <p>{t(`telegramImport.state.${intent.state}`)}</p>
            {intent.documentId && <Link to={`/documents/${intent.documentId}`}>{t("telegramImport.open")}</Link>}
          </article>
        ))}
      </>}
    </section>
  );
}
