import { useEffect, useState, type FormEvent } from "react";
import { Link, useLocation, useNavigate, useParams, useSearchParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { useAppSelector } from "../../store/hooks";
import { RegisterDocument } from "./RegisterDocument";
import { TelegramDocumentImportLink } from "./TelegramDocumentImportLink";
import { DocumentQuestionsPanel } from "./DocumentQuestionsPanel";
import { DocumentDetail } from "./DocumentDetail";
import { documentError, documentPageSize, documentsApi, type HouseholdDocument } from "./documentsApi";
import "./documents.css";

export function DocumentsPage() {
  const { t } = useTranslation("documents");
  const familyId = useAppSelector(state => state.household.family?.familyId);
  const members = useAppSelector(state => state.household.members);
  const { documentId } = useParams();
  const navigate = useNavigate();
  const location = useLocation();
  const savedDocument = (location.state as { savedDocument?: Pick<HouseholdDocument, "id" | "searchState" | "searchError"> } | null)?.savedDocument;
  const [searchParams] = useSearchParams();
  const assetId = searchParams.get("assetId") || undefined;
  const revision = Number(searchParams.get("revision"));
  const page = Number(searchParams.get("page"));
  const citation = Number.isSafeInteger(revision) && revision > 0 && Number.isSafeInteger(page) && page > 0
    ? { revision, page }
    : undefined;
  const [documents, setDocuments] = useState<HouseholdDocument[]>([]);
  const [selected, setSelected] = useState<HouseholdDocument>();
  const [filter, setFilter] = useState("");
  const [offset, setOffset] = useState(0);
  const [contentSearchConfigured, setContentSearchConfigured] = useState(false);
  const [questionsConfigured, setQuestionsConfigured] = useState(false);
  const [pdfAvailable, setPdfAvailable] = useState<boolean>();
  const [showCreate, setShowCreate] = useState(false);
  const [refresh, setRefresh] = useState(0);
  const [pending, setPending] = useState(true);
  const [error, setError] = useState("");

  useEffect(() => {
    if (!familyId) return;
    const controller = new AbortController();
    const signal = controller.signal;

    async function load(id: string) {
      setPending(true);
      setError("");
      try {
        const status = await documentsApi.status(id, signal);
        if (!signal.aborted) {
          setPdfAvailable(status.pdfAvailable);
          setContentSearchConfigured(status.contentSearchConfigured);
          setQuestionsConfigured(status.questionsConfigured === true);
        }
        if (documentId) {
          const result = await documentsApi.detail(id, documentId, signal);
          if (!signal.aborted) setSelected(result);
        } else {
          const result = await documentsApi.list(id, filter, offset, signal, assetId);
          if (!signal.aborted) setDocuments(result.documents);
        }
      } catch (e) {
        if (!signal.aborted) setError(documentError(e));
      } finally {
        if (!signal.aborted) setPending(false);
      }
    }

    void load(familyId);
    return () => controller.abort();
  }, [familyId, documentId, filter, offset, refresh, assetId]);

  function search(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setOffset(0);
    setFilter(String(new FormData(event.currentTarget).get("title") ?? "").trim());
  }

  if (!familyId) return null;
  if (documentId) return (
    <section className="documents-page">
      <Link to={assetId ? `/documents?assetId=${encodeURIComponent(assetId)}` : "/documents"}>{t("back")}</Link>
      {pending && <p role="status">{t("loading")}</p>}
      {error && <p className="documents-error" role="alert">{t(error)}</p>}
      {savedDocument && savedDocument.id === documentId && savedDocument.searchState && (
        <div className="documents-panel" role="status">
          <p>{t(`index.upload.${savedDocument.searchState}`)}</p>
          {savedDocument.searchError && <p>{t(documentError({ code: savedDocument.searchError }))}</p>}
        </div>
      )}
      {!pending && !error && selected?.id === documentId && (
        <DocumentDetail key={documentId} document={selected} familyId={familyId} members={members}
          citation={citation} questionsConfigured={questionsConfigured} pdfAvailable={pdfAvailable !== false} onSaved={setSelected} onDeleted={() => navigate("/documents", { replace: true })} onRefresh={() => setRefresh(value => value + 1)} />
      )}
    </section>
  );

  return (
    <section className="documents-page">
      <header className="documents-header">
        <h1>{t(assetId ? "asset.documents" : "heading")}</h1>
        {!assetId && !showCreate && !error && <button type="button" className="btn" onClick={() => setShowCreate(true)}>{t("add")}</button>}
      </header>
      {assetId ? (
        <div className="documents-actions">
          <Link to={`/assets/${encodeURIComponent(assetId)}`}>{t("asset.open")}</Link>
          <Link to="/documents">{t("back")}</Link>
        </div>
      ) : !error && (
        <div className="documents-actions">
          {contentSearchConfigured && <Link className="btn btn-ghost" to="/documents/search">{t("content.heading")}</Link>}
          <TelegramDocumentImportLink familyId={familyId} />
        </div>
      )}
      {!pending && !error && questionsConfigured && !assetId && !showCreate && (
        <DocumentQuestionsPanel key={familyId} familyId={familyId} />
      )}
      {pdfAvailable === false && !error && <p role="status">{t("errors.pdfUnavailable")}</p>}
      {showCreate && <RegisterDocument familyId={familyId} pdfAvailable={pdfAvailable !== false} contentSearchConfigured={contentSearchConfigured} onCancel={() => setShowCreate(false)} onSaved={(document) => {
        setShowCreate(false);
        navigate(`/documents/${document.id}`, { state: { savedDocument: {
          id: document.id, searchState: document.searchState, searchError: document.searchError,
        } } });
      }} />}
      <form className="documents-search" onSubmit={search}>
        <label>{t("searchLabel")}<input type="search" name="title" defaultValue={filter} maxLength={160} /></label>
        <button type="submit" className="btn btn-ghost">{t("search")}</button>
      </form>
      {pending && <p role="status">{t("loading")}</p>}
      {error && <p className="documents-error" role="alert">{t(error)}</p>}
      {!pending && !error && (
        <>
          {documents.length === 0 && <p>{t(filter ? "noMatches" : "empty")}</p>}
          <ul className="documents-list">
            {documents.map(document => (
              <li key={document.id}>
                <Link to={`/documents/${document.id}${assetId ? `?assetId=${encodeURIComponent(assetId)}` : ""}`}>
                  <strong>{document.title}</strong>
                  {document.synopsis?.text && <span>{document.synopsis.text}</span>}
                  <span>{document.provenance} · {t(document.kind)}</span>
                </Link>
              </li>
            ))}
          </ul>
          <nav className="documents-actions" aria-label={t("paging")}>
            {offset > 0 && <button className="btn btn-ghost" onClick={() => setOffset(offset - documentPageSize)}>{t("previous")}</button>}
            {documents.length === documentPageSize && <button className="btn btn-ghost" onClick={() => setOffset(offset + documentPageSize)}>{t("next")}</button>}
          </nav>
        </>
      )}
    </section>
  );
}
