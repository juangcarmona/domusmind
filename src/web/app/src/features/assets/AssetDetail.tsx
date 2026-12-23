import { useRef, useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { Link } from "react-router-dom";
import { assetsApi, type HouseholdAsset } from "../../api/assetsApi";
import type { ApiError } from "../../api/request";

interface AssetDetailProps {
  familyId: string;
  asset: HouseholdAsset;
  documentsAvailable: boolean;
  onChanged: (asset: HouseholdAsset) => void;
}

type Notice = "saved" | "archivedSuccess" | "restoredSuccess" | "changed" | "mutationUncertain" |
  "saveError" | "refreshError" | "refreshed";

export function AssetDetail({ familyId, asset, documentsAvailable, onChanged }: AssetDetailProps) {
  const { t } = useTranslation("assets");
  const { t: tCommon } = useTranslation("common");
  const [draft, setDraft] = useState<HouseholdAsset | null>(null);
  const [notice, setNotice] = useState<Notice | null>(null);
  const [needsReload, setNeedsReload] = useState(false);
  const [busy, setBusy] = useState(false);
  const working = useRef(false);

  async function run(action: () => Promise<void>) {
    if (working.current) return;
    working.current = true;
    setBusy(true);
    try {
      await action();
    } finally {
      working.current = false;
      setBusy(false);
    }
  }

  async function fetchCurrent(message: Notice) {
    try {
      const current = await assetsApi.detail(familyId, asset.id);
      onChanged(current);
      setNeedsReload(false);
      setNotice(message);
    } catch {
      setNeedsReload(true);
      setNotice("refreshError");
    }
  }

  async function mutate(action: () => Promise<HouseholdAsset>, success: Notice) {
    setNotice(null);
    try {
      const current = await action();
      onChanged(current);
      setDraft(null);
      setNotice(success);
    } catch (error) {
      const status = (error as ApiError).status;
      if (status === 409 || status === 403 || status === 404 || !status || status >= 500) {
        setDraft(null);
        await fetchCurrent(status === 409 ? "changed" : "mutationUncertain");
        return;
      }

      setNotice("saveError");
    }
  }

  function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!draft || working.current) return;
    const values = new FormData(event.currentTarget);
    const name = String(values.get("name") ?? "").trim();
    const serialNumber = String(values.get("serialNumber") ?? "").trim() || null;
    if (!name) {
      setNotice("saveError");
      return;
    }

    void run(() => mutate(() => assetsApi.update(familyId, draft, name, serialNumber), "saved"));
  }

  if (needsReload) return (
    <div role="alert">
      <p>{t("refreshError")}</p>
      <button type="button" className="btn btn-ghost" disabled={busy}
        onClick={() => void run(() => fetchCurrent("refreshed"))}>{t("retry")}</button>
    </div>
  );

  const archived = asset.status === "Archived";
  const canEdit = Number.isSafeInteger(asset.revision) && asset.revision >= 0;
  const alert = notice === "changed" || notice === "mutationUncertain" || notice === "saveError";

  return (
    <>
      <h2>{asset.name}</h2>
      <dl>
        <dt>{t("category")}</dt><dd>{t(`categories.${asset.category}`, { defaultValue: asset.category })}</dd>
        <dt>{t("status")}</dt><dd>{t(archived ? "archived" : "active")}</dd>
        {asset.make && <><dt>{t("make")}</dt><dd>{asset.make}</dd></>}
        {asset.model && <><dt>{t("model")}</dt><dd>{asset.model}</dd></>}
        {asset.serialNumber && <><dt>{t("serialNumber")}</dt><dd>{asset.serialNumber}</dd></>}
        {asset.managementBasis && <><dt>{t("managementBasis")}</dt><dd>{asset.managementBasis}</dd></>}
      </dl>
      {notice && <p className={alert ? "error-msg" : undefined} role={alert ? "alert" : "status"}>{t(notice)}</p>}
      {canEdit && (draft ? (
        <form onSubmit={save} aria-label={t("edit")}>
          <fieldset disabled={busy}>
            <div className="form-group">
              <label htmlFor="edit-asset-name">{t("name")}</label>
              <input id="edit-asset-name" className="form-control" name="name" defaultValue={draft.name} required />
            </div>
            <div className="form-group">
              <label htmlFor="edit-asset-serial">{t("serialNumber")}</label>
              <input id="edit-asset-serial" className="form-control" name="serialNumber"
                defaultValue={draft.serialNumber ?? ""} />
            </div>
            <div className="assets-actions">
              <button type="submit" className="btn">{t("saveEdit")}</button>
              <button type="button" className="btn btn-ghost" onClick={() => {
                setNotice(null);
                setDraft(null);
              }}>{tCommon("cancel")}</button>
            </div>
          </fieldset>
        </form>
      ) : (
        <div className="assets-actions">
          {!archived && <button type="button" className="btn" disabled={busy} onClick={() => {
            setNotice(null);
            setDraft(asset);
          }}>{t("edit")}</button>}
          <button type="button" className="btn btn-ghost" disabled={busy} onClick={() => void run(() =>
            mutate(() => assetsApi.setArchived(familyId, asset, !archived), archived ? "restoredSuccess" : "archivedSuccess")
          )}>{t(archived ? "restore" : "archive")}</button>
        </div>
      ))}
      {documentsAvailable && <Link to={`/documents?assetId=${asset.id}`}>{t("documents")}</Link>}
    </>
  );
}
