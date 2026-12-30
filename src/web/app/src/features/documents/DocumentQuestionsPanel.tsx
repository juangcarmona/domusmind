import { useEffect, useRef, useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { Link } from "react-router-dom";
import { documentError } from "./documentsApi";
import { documentsContentApi, type DocumentQuestionResult } from "./documentsContentApi";

interface Props {
  familyId: string;
  selectedPdf?: { id: string; revision: number; title: string };
}

export function DocumentQuestionsPanel({ familyId, selectedPdf }: Props) {
  const { t, i18n } = useTranslation("documents");
  const attempt = useRef<AbortController | null>(null);
  const [selectedOnly, setSelectedOnly] = useState(false);
  const [result, setResult] = useState<DocumentQuestionResult>();
  const [pending, setPending] = useState(false);
  const [error, setError] = useState("");

  useEffect(() => () => attempt.current?.abort(), []);

  function clearAttempt() {
    attempt.current?.abort();
    attempt.current = null;
    setPending(false);
    setResult(undefined);
    setError("");
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const question = String(new FormData(event.currentTarget).get("question") ?? "").trim();
    if (!question) return;

    clearAttempt();
    if (new TextEncoder().encode(question).length > 2048) {
      setError("questions.tooLong");
      return;
    }

    const controller = new AbortController();
    attempt.current = controller;
    setPending(true);
    try {
      const answer = await documentsContentApi.ask(familyId, question, i18n.resolvedLanguage ?? "en",
        selectedOnly ? selectedPdf : undefined, controller.signal);
      if (attempt.current === controller) setResult(answer);
    } catch (e) {
      if (attempt.current === controller) setError(documentError(e));
    } finally {
      if (attempt.current === controller) {
        attempt.current = null;
        setPending(false);
      }
    }
  }

  return (
    <section className="documents-panel" aria-label={t("questions.heading")}>
      <h2>{t("questions.heading")}</h2>
      <p>{t("questions.disclosure")}</p>
      <form onSubmit={submit}>
        <label>{t("questions.prompt")}
          <input type="text" name="question" maxLength={2048} required onChange={clearAttempt} />
        </label>
        {selectedPdf && <label className="documents-checkbox">
          <input type="checkbox" checked={selectedOnly} onChange={(event) => {
            clearAttempt();
            setSelectedOnly(event.target.checked);
          }} />
          {t("questions.onlyPdf", { title: selectedPdf.title })}
        </label>}
        <div className="documents-actions">
          <button type="submit" className="btn btn-ghost" disabled={pending}>{t("questions.submit")}</button>
          <Link to="/documents/search">{t("content.heading")}</Link>
        </div>
      </form>
      {pending && <p role="status">{t("questions.working")}</p>}
      {error && <p className="documents-error" role="alert">{t(error)}</p>}
      {result?.dateLabel && <p>{t("questions.dateLabel", { dates: result.dateLabel })}</p>}
      {result?.status === "insufficient_evidence" && <p role="status">{t("questions.insufficient")}</p>}
      {result && (result.status === "reading" || result.status === "partial" || result.status === "unreadable") &&
        <p role="status">{t(`questions.${result.status}`)}</p>}
      {result?.status === "answered" && (
        <div aria-live="polite">
          <h3>{t("questions.answer")}</h3>
          <ul>
            {result.quotes.map((quote, index) => (
              <li key={index}>
                <p>{quote.text}</p>
                <Link to={`/documents/${quote.documentId}?revision=${quote.fileRevision}&page=${quote.startPage}`}>
                  {quote.title} · {t("content.pages", {
                    start: quote.startPage, end: quote.endPage, revision: quote.fileRevision,
                  })}
                </Link>
              </li>
            ))}
          </ul>
        </div>
      )}
    </section>
  );
}
