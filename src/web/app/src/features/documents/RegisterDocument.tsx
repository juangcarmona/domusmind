import { useRef, useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { documentError, documentPdfLimit, documentRequestId, documentsApi, type HouseholdDocument } from "./documentsApi";

interface Props {
  familyId: string;
  pdfAvailable: boolean;
  contentSearchConfigured: boolean;
  onSaved: (document: HouseholdDocument) => void;
  onCancel: () => void;
}

export function RegisterDocument({ familyId, pdfAvailable, contentSearchConfigured, onSaved, onCancel }: Props) {
  const { t } = useTranslation("documents");
  const [selectedKind, setKind] = useState<"pdf" | "external">(pdfAvailable ? "pdf" : "external");
  const kind = pdfAvailable ? selectedKind : "external";
  const [familyDocument, setFamilyDocument] = useState(true);
  const [pending, setPending] = useState(false);
  const [error, setError] = useState("");
  const requestId = useRef<string | null>(null);
  const saving = useRef(false);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (saving.current) return;
    const form = new FormData(event.currentTarget);
    const pdf = form.get("pdf");
    if (kind === "pdf" && (!(pdf instanceof File) || pdf.size <= 0 || pdf.size > documentPdfLimit)) {
      setError(pdf instanceof File && pdf.size > documentPdfLimit ? "errors.size" : "errors.pdf");
      return;
    }

    saving.current = true;
    setPending(true);
    setError("");
    requestId.current ??= documentRequestId();
    const input = {
      requestId: requestId.current,
      title: String(form.get("title") ?? ""),
      provenance: String(form.get("provenance") ?? ""),
    };
    try {
      const result = kind === "pdf" && pdf instanceof File
        ? await documentsApi.upload(familyId, input, pdf, !familyDocument && contentSearchConfigured && form.has("allowContentSearch"), familyDocument)
        : await documentsApi.registerReference(familyId, input, String(form.get("url") ?? ""), familyDocument);
      onSaved(result);
    } catch (e) {
      setError(documentError(e));
    } finally {
      saving.current = false;
      setPending(false);
    }
  }

  return (
    <form className="documents-panel" onSubmit={(event) => void submit(event)} onChange={(event) => {
      if (!(event.target instanceof HTMLInputElement && event.target.name === "allowContentSearch"))
        requestId.current = null;
    }}>
      <h2>{t("add")}</h2>
      <fieldset disabled={pending}>
        <label>{t("kind")}
          <select value={kind} onChange={(event) => setKind(event.target.value === "pdf" ? "pdf" : "external")}>
            <option value="pdf" disabled={!pdfAvailable}>{t("pdf")}</option>
            <option value="external">{t("external")}</option>
          </select>
        </label>
        <label>{t("sharing.destination")}
          <select value={familyDocument ? "family" : "private"} onChange={(event) => setFamilyDocument(event.target.value === "family")}>
            <option value="family">{t("sharing.family")}</option>
            <option value="private">{t("sharing.private")}</option>
          </select>
        </label>
        <label>{t("title")}<input name="title" required maxLength={160} /></label>
        <label>{t("provenance")}<input name="provenance" required maxLength={300} /></label>
        {kind === "pdf" ? (
          <label>{t("file")}<input name="pdf" type="file" accept=".pdf,application/pdf" required />
            <small>{t("fileLimit")}</small>
          </label>
        ) : (
          <label>{t("url")}<input name="url" type="url" inputMode="url" required maxLength={2048} />
            <small>{t("externalAccess")}</small>
          </label>
        )}
        {!familyDocument && kind === "pdf" && contentSearchConfigured && (
          <label className="documents-checkbox">
            <input type="checkbox" name="allowContentSearch" />
            <span>{t("index.searchOnUpload")}<small>{t("index.searchOnUploadHelp")}</small></span>
          </label>
        )}
        <small>{t(familyDocument ? "sharing.automatic" : "privateByDefault")}</small>
        <div className="documents-actions">
          <button type="submit" className="btn">{t(pending ? "saving" : "save")}</button>
          <button type="button" className="btn btn-ghost" onClick={onCancel}>{t("cancel")}</button>
        </div>
      </fieldset>
      {error && <p className="documents-error" role="alert">{t(error)}</p>}
    </form>
  );
}
