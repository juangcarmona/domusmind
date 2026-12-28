import { useRef, useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { Link } from "react-router-dom";
import { assetsApi, type AssetLocation, type HouseholdAsset } from "../../api/assetsApi";
import { StorageFields } from "./StorageFields";
import { readStorage } from "./readStorage";
import type { ApiError } from "../../api/request";

interface AssetDetailProps {
  familyId: string;
  asset: HouseholdAsset;
  locations?: readonly AssetLocation[];
  documentsAvailable: boolean;
  onChanged: (asset: HouseholdAsset) => void;
}

type Notice = "saved" | "archivedSuccess" | "restoredSuccess" | "changed" | "mutationUncertain" |
  "saveError" | "refreshError" | "refreshed";

export function AssetDetail({ familyId, asset, locations, documentsAvailable, onChanged }: AssetDetailProps) {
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

    const updated = {
      ...draft,
      make: values.has("make") ? String(values.get("make")).trim() || null : draft.make,
      locationId: values.has("locationId") ? String(values.get("locationId")) || null : draft.locationId,
      storage: readStorage(values, draft.storage?.vintage),
    };
    void run(() => mutate(() => assetsApi.update(familyId, updated, name, serialNumber), "saved"));
  }

  if (needsReload) return (
    <div role="alert">
      <p>{t("refreshError")}</p>
      <button type="button" className="btn btn-ghost" disabled={busy}
        onClick={() => void run(() => fetchCurrent("refreshed"))}>{t("retry")}</button>
    </div>
  );

  const location = locations?.find(value => value.id === asset.locationId);
  const wine = asset.category === "Wine";
  const archived = asset.status === "Archived";
  const canEdit = Number.isSafeInteger(asset.revision) && asset.revision >= 0;
  const alert = notice === "changed" || notice === "mutationUncertain" || notice === "saveError";

  return (
    <>
      <h2>{asset.name}</h2>
      <dl>
        <dt>{t("category")}</dt><dd>{t(`categories.${asset.category}`, { defaultValue: asset.category })}</dd>
        <dt>{t("status")}</dt><dd>{t(archived ? "archived" : "active")}</dd>
        {asset.make && <><dt>{t(wine ? "storage.producer" : "make")}</dt><dd>{asset.make}</dd></>}
        {asset.model && <><dt>{t("model")}</dt><dd>{asset.model}</dd></>}
        {asset.serialNumber && <><dt>{t("serialNumber")}</dt><dd>{asset.serialNumber}</dd></>}
        {location && <><dt>{t("storage.location")}</dt><dd>{location.name}</dd></>}
        {asset.storage?.placement && <><dt>{t("storage.placement")}</dt><dd>{asset.storage.placement}</dd></>}
        {asset.storage?.quantity != null && <><dt>{t(wine ? "storage.bottles" : "storage.quantity")}</dt><dd>{asset.storage.quantity}</dd></>}
        {asset.storage?.vintage != null && <><dt>{t("storage.vintage")}</dt><dd>{asset.storage.vintage}</dd></>}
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
            <StorageFields prefix="edit-asset" locations={locations} locationId={draft.locationId}
              storage={draft.storage} wine={wine} />
            {wine && <div className="form-group">
              <label htmlFor="edit-asset-producer">{t("storage.producer")}</label>
              <input id="edit-asset-producer" className="form-control" name="make" defaultValue={draft.make ?? ""} />
            </div>}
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
