import { useEffect, useRef, useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { Link } from "react-router-dom";
import { useAppSelector } from "../../store/hooks";
import { documentsContentApi, type DocumentContentPassage } from "./documentsContentApi";
import { documentError } from "./documentsApi";
import "./documents.css";

export function DocumentContentSearchPage() {
  const { t } = useTranslation("documents");
  const familyId = useAppSelector(state => state.household.family?.familyId);
  const [passages, setPassages] = useState<DocumentContentPassage[]>();
  const [pending, setPending] = useState(false);
  const [error, setError] = useState("");
  const search = useRef<AbortController | null>(null);

  useEffect(() => () => search.current?.abort(), [familyId]);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!familyId) return;
    const input = new FormData(event.currentTarget);
    const query = String(input.get("query") ?? "").trim();
    if (!query) return;

    search.current?.abort();
    const controller = new AbortController();
    search.current = controller;
    setPassages(undefined);
    setError("");
    setPending(true);
    const mode = input.get("mode") === "semantic" ? "semantic" : "text";
    try {
      const result = await documentsContentApi.search(familyId, query, mode, controller.signal);
      if (!controller.signal.aborted) setPassages(result.passages);
    } catch (e) {
      if (!controller.signal.aborted) setError(documentError(e));
    } finally {
      if (!controller.signal.aborted) setPending(false);
    }
  }

  return (
    <section className="documents-page">
      <Link to="/documents">{t("back")}</Link>
      <h1>{t("content.heading")}</h1>
      <form className="documents-panel" onSubmit={(event) => void submit(event)}>
        <fieldset>
          <label>{t("content.query")}<input type="search" name="query" maxLength={2000} required /></label>
          <label>{t("content.mode")}
            <select name="mode">
              <option value="semantic">{t("content.semantic")}</option>
              <option value="text">{t("content.text")}</option>
            </select>
          </label>
          <div className="documents-actions"><button type="submit" className="btn">{t("search")}</button></div>
        </fieldset>
      </form>
      {pending && <p role="status">{t("loading")}</p>}
      {error && <p className="documents-error" role="alert">{t(error)}</p>}
      {passages?.length === 0 && <p>{t("content.empty")}</p>}
      {(passages ?? []).map((passage, i) => (
        <article className="documents-panel" key={`${passage.documentId}-${passage.fileRevision}-${i}`}>
          <h2>{passage.title}</h2>
          <p>{t("content.pages", { start: passage.startPage, end: passage.endPage, revision: passage.fileRevision })}</p>
          <p className="documents-evidence">{passage.text}</p>
          <Link className="btn btn-ghost" to={`/documents/${passage.documentId}?revision=${passage.fileRevision}&page=${passage.startPage}`}>
            {t("content.original")}
          </Link>
        </article>
      ))}
    </section>
  );
}
