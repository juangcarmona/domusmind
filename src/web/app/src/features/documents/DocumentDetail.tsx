import { useRef, useState, type FormEvent } from "react";
import { Link } from "react-router-dom";
import { DocumentAssetAssociation } from "./DocumentAssetAssociation";
import { DocumentQuestionsPanel } from "./DocumentQuestionsPanel";
import { DocumentSynopsisPanel } from "./DocumentSynopsisPanel";
import { DocumentIndexPanel } from "./DocumentIndexPanel";
import { useTranslation } from "react-i18next";
import { documentError, documentPdfLimit, documentRequestId, documentsApi, type HouseholdDocument } from "./documentsApi";
import type { FamilyMemberResponse } from "../../api/types/memberTypes";

interface Props {
  familyId: string;
  members: FamilyMemberResponse[];
  document: HouseholdDocument;
  pdfAvailable: boolean;
  questionsConfigured: boolean;
  citation?: { revision: number; page: number };
  onSaved: (document: HouseholdDocument) => void;
  onRefresh: () => void;
  onDeleted?: () => void;
}

export function DocumentDetail({ familyId, members, document, pdfAvailable, questionsConfigured, citation, onSaved, onRefresh, onDeleted }: Props) {
  const { t, i18n } = useTranslation("documents");
  const [pending, setPending] = useState(false);
  const [error, setError] = useState("");
  const requestId = useRef<string | null>(null);
  const acting = useRef(false);

  async function act(operation: () => Promise<void>) {
    if (acting.current) return;
    acting.current = true;
    setPending(true);
    setError("");
    try {
      await operation();
    } catch (e) {
      setError(documentError(e));
    } finally {
      acting.current = false;
      setPending(false);
    }
  }

  function replace(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const pdf = new FormData(form).get("pdf");
    if (!(pdf instanceof File) || pdf.size <= 0 || pdf.size > documentPdfLimit) {
      setError(pdf instanceof File && pdf.size > documentPdfLimit ? "errors.size" : "errors.pdf");
      return;
    }
    void act(async () => {
      requestId.current ??= documentRequestId();
      const saved = await documentsApi.replace(familyId, document, requestId.current, pdf);
      requestId.current = null;
      form.reset();
      onSaved(saved);
    });
  }

  function setReaders(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    const memberIds = form.getAll("readers").map(String);
    const wholeFamily = form.has("wholeFamily");
    void act(async () => onSaved(await documentsApi.setReaders(familyId, document, memberIds, wholeFamily)));
  }

  function download() {
    void act(async () => {
      const file = await documentsApi.download(familyId, document.id, citation?.revision);
      const url = URL.createObjectURL(file);
      const link = window.document.createElement("a");
      link.href = url;
      link.download = `${document.title.replace(/[^\p{L}\p{N}_ -]/gu, "_")}.pdf`;
      link.click();
      window.setTimeout(() => URL.revokeObjectURL(url), 10_000);
    });
  }

  const staleCitation = citation !== undefined && document.revision !== citation.revision;
  const eligible = members.filter(member => (document.isFamilyDocument || member.memberId !== document.ownerId && (document.ownerId || !member.isCurrentUser)) && member.accessStatus === "Active");
  const unavailableReaders = document.readerIds.filter(id => !eligible.some(member => member.memberId === id));

  return (
    <>
      <article className="documents-panel">
        <h1>{document.title}</h1>
        <dl className="documents-metadata">
          <dt>{t("provenance")}</dt><dd>{document.provenance}</dd>
          <dt>{t("state")}</dt><dd>{t(document.state)}</dd>
          {document.revision && <><dt>{t("revision")}</dt><dd>{document.revision}</dd></>}
          <dt>{t("modified")}</dt>
          <dd>{new Intl.DateTimeFormat(i18n.language, { dateStyle: "medium" }).format(new Date(document.updatedAtUtc))}</dd>
        </dl>
        {document.kind === "pdf" && !pdfAvailable && <p role="status">{t("errors.pdfUnavailable")}</p>}
        {staleCitation && <p className="documents-error" role="alert">{t("content.staleCitation")}</p>}
        {citation && !staleCitation && <p>{t("content.citedPage", { page: citation.page, revision: citation.revision })}</p>}
        <div className="documents-actions">
          {staleCitation && <Link to={`/documents/${document.id}`}>{t("content.current")}</Link>}
          {document.kind === "pdf" && !staleCitation && (
            <button type="button" className="btn" onClick={download} disabled={pending || !pdfAvailable}>{t("download")}</button>
          )}
          {document.externalUrl && (
            <a className="btn" href={document.externalUrl} target="_blank" rel="noopener noreferrer">{t("openExternal")}</a>
          )}
        </div>
      </article>
      {!citation && document.kind === "pdf" && <DocumentSynopsisPanel key={`synopsis:${document.id}:${document.revision}:${document.version}`} familyId={familyId} document={document} />}
      {questionsConfigured && !citation && document.kind === "pdf" && document.revision !== null && (
        <DocumentQuestionsPanel key={`${familyId}:${document.id}:${document.version}`} familyId={familyId}
          selectedPdf={{ id: document.id, revision: document.revision, title: document.title }} />
      )}
      {!citation && (document.canManage || document.assetId) && (
        <DocumentAssetAssociation key={`asset:${document.version}`} familyId={familyId} document={document}
          onSaved={onSaved} onRefresh={onRefresh} />
      )}
      {error && <p className="documents-error" role="alert">{t(error)}</p>}
      {error === "errors.changed" && <button className="btn btn-ghost" onClick={onRefresh}>{t("reload")}</button>}
      {document.canRevokeTelegramSearch && !citation && (
        <section className="documents-panel">
          <h2>{t("telegramImport.groupSearch")}</h2>
          <div className="documents-actions">
            <button type="button" className="btn btn-ghost" disabled={pending} onClick={() =>
              void act(async () => onSaved(await documentsApi.revokeTelegramSearch(familyId, document.id)))}>
              {t("telegramImport.revokeGroupSearch")}
            </button>
          </div>
        </section>
      )}
      {(document.canManage || document.isFamilyDocument) && document.kind === "pdf" && !citation && (
        <DocumentIndexPanel key={`search:${document.version}`} familyId={familyId} documentId={document.id} automatic={document.isFamilyDocument} />
      )}
      {document.canManage && document.kind === "pdf" && !citation && pdfAvailable && (
        <form className="documents-panel" onSubmit={replace}>
          <h2>{t("replace")}</h2>
          <fieldset disabled={pending}>
            <label>{t("file")}
              <input name="pdf" type="file" accept=".pdf,application/pdf" required
                onChange={() => { requestId.current = null; }} />
            </label>
            <small>{t("revisionHelp")}</small>
            <div className="documents-actions"><button type="submit" className="btn">{t("saveRevision")}</button></div>
          </fieldset>
        </form>
      )}
      {document.canManage && !citation && (
        <section className="documents-panel">
          <h2>{t("deletion.heading")}</h2><p>{t("deletion.warning")}</p>
          <button type="button" className="btn btn-ghost" disabled={pending} onClick={() => {
            if (window.confirm(t("deletion.confirm"))) void act(async () => {
              await documentsApi.delete(familyId, document);
              onDeleted?.();
            });
          }}>{t("deletion.action")}</button>
        </section>
      )}
      {document.canManage && !citation && (
        <form className="documents-panel" onSubmit={setReaders} key={`readers:${document.version}`}>
          <h2>{t("readers")}</h2>
          <fieldset disabled={pending}>
            <legend>{t("readersHelp")}</legend>
            {document.isFamilyDocument && <label className="documents-checkbox">
              <input type="checkbox" name="wholeFamily" defaultChecked={document.shareWithWholeFamily} />
              {t("sharing.wholeFamily")}
            </label>}
            {document.isFamilyDocument && <small>{t("sharing.restrictHelp")}</small>}
            {eligible.map(member => (
              <label className="documents-checkbox" key={member.memberId}>
                <input type="checkbox" name="readers" value={member.memberId}
                  defaultChecked={document.readerIds.includes(member.memberId)} />
                {member.preferredName ?? member.name}
              </label>
            ))}
            {eligible.length === 0 && <small>{t("noReaders")}</small>}
            {unavailableReaders.length > 0 && <small>{t("pruneReaders", { count: unavailableReaders.length })}</small>}
            <div className="documents-actions"><button type="submit" className="btn">{t("saveReaders")}</button></div>
          </fieldset>
        </form>
      )}
    </>
  );
}
