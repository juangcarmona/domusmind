import { useEffect, useRef, useState, type FormEvent } from "react";
import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { assetsApi, type HouseholdAsset } from "../../api/assetsApi";
import { documentError, documentsApi, type HouseholdDocument } from "./documentsApi";

interface Props {
  familyId: string;
  document: HouseholdDocument;
  onSaved: (document: HouseholdDocument) => void;
  onRefresh: () => void;
}

export function DocumentAssetAssociation({ familyId, document, onSaved, onRefresh }: Props) {
  const { t } = useTranslation("documents");
  const [assets, setAssets] = useState<HouseholdAsset[]>();
  const [selection, setSelection] = useState(document.assetId ?? "");
  const [error, setError] = useState("");
  const [pending, setPending] = useState(false);
  const saving = useRef(false);

  useEffect(() => {
    const controller = new AbortController();
    assetsApi.list(familyId, controller.signal).then(result => {
      if (!controller.signal.aborted) setAssets(result);
    }).catch(() => {
      if (!controller.signal.aborted) setError("asset.load");
    });
    return () => controller.abort();
  }, [familyId]);

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (saving.current) return;
    saving.current = true;
    setPending(true);
    setError("");
    try {
      onSaved(await documentsApi.setAsset(familyId, document, selection || null));
    } catch (reason) {
      setError(documentError(reason));
    } finally {
      saving.current = false;
      setPending(false);
    }
  }

  const linked = assets?.find(asset => asset.id === document.assetId);
  return (
    <section className="documents-panel" aria-label={t("asset.heading")}>
      {linked && <Link to={`/assets/${linked.id}`}>{linked.name}</Link>}
      {document.canManage && assets && (
        <form onSubmit={event => void save(event)}>
          <fieldset disabled={pending}>
            <label>{t("asset.select")}
              <select value={selection} onChange={(event) => setSelection(event.target.value)}>
                <option value="">{t("asset.none")}</option>
                {assets.filter(asset => asset.status === "Active" || asset.id === document.assetId)
                  .map(asset => <option key={asset.id} value={asset.id}>{asset.name}</option>)}
              </select>
            </label>
            <small>{t("asset.help")}</small>
            <div className="documents-actions">
              <button type="submit" className="btn btn-ghost" disabled={selection === (document.assetId ?? "")}>
                {t("asset.save")}
              </button>
            </div>
          </fieldset>
        </form>
      )}
      {error && <p className="documents-error" role="alert">{t(error)}</p>}
      {error === "errors.changed" && <button className="btn btn-ghost" onClick={onRefresh}>{t("reload")}</button>}
    </section>
  );
}
