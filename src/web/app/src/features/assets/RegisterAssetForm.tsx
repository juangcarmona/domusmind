import { useEffect, useRef, useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { assetsApi, type AssetLocation, type HouseholdAsset } from "../../api/assetsApi";
import { StorageFields } from "./StorageFields";
import { readStorage } from "./readStorage";
import type { ApiError } from "../../api/request";

interface RegisterAssetFormProps {
  familyId: string;
  locations: readonly AssetLocation[];
  locationId?: string;
  requireLocation?: boolean;
  onRegistered: (asset: HouseholdAsset) => void;
}

export function RegisterAssetForm({ familyId, locations, locationId, requireLocation, onRegistered }: RegisterAssetFormProps) {
  const { t } = useTranslation("assets");
  const { t: tCommon } = useTranslation("common");
  const [category, setCategory] = useState("");
  const [categories, setCategories] = useState<string[] | null>(null);
  const [categoriesFailed, setCategoriesFailed] = useState(false);
  const [submitting, setSubmitting] = useState(false);
  const [submitError, setSubmitError] = useState<"registerError" | "registerUncertain" | null>(null);
  const inFlight = useRef(false);
  const active = useRef(false);

  useEffect(() => {
    active.current = true;
    const controller = new AbortController();
    assetsApi.categories(familyId, controller.signal).then(
      (result) => { if (!controller.signal.aborted) setCategories(result); },
      () => { if (!controller.signal.aborted) setCategoriesFailed(true); },
    );
    return () => {
      active.current = false;
      controller.abort();
    };
  }, [familyId]);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (inFlight.current || !categories || submitError === "registerUncertain") return;

    const fields = new FormData(event.currentTarget);
    const name = String(fields.get("name") ?? "").trim();
    const category = String(fields.get("category") ?? "");
    if (!name || !categories.includes(category)) {
      setSubmitError("registerError");
      return;
    }

    inFlight.current = true;
    setSubmitting(true);
    setSubmitError(null);
    try {
      const asset = await assetsApi.register(familyId, {
        name,
        category,
        make: String(fields.get("make") ?? "").trim() || undefined,
        model: String(fields.get("model") ?? "").trim() || undefined,
        serialNumber: String(fields.get("serialNumber") ?? "").trim() || undefined,
        locationId: String(fields.get("locationId") ?? "") || undefined,
        storage: readStorage(fields),
      });
      if (active.current) onRegistered(asset);
    } catch (error) {
      if (!active.current) return;
      const status = (error as ApiError).status;
      setSubmitError(status >= 400 && status < 500 ? "registerError" : "registerUncertain");
    } finally {
      inFlight.current = false;
      if (active.current) setSubmitting(false);
    }
  }

  if (categoriesFailed) return <p role="alert">{t("loadError")}</p>;
  if (!categories) return <p role="status">{tCommon("loading")}</p>;

  return (
    <form onSubmit={handleSubmit}>
      <fieldset disabled={submitting}>
        <div className="form-group">
          <label htmlFor="asset-name">{t("name")}</label>
          <input id="asset-name" className="form-control" name="name" required />
        </div>
        <div className="form-group">
          <label htmlFor="asset-category">{t("category")}</label>
          <select id="asset-category" className="form-control" name="category" value={category} onChange={event => setCategory(event.target.value)} required>
            <option value="" disabled>{t("chooseCategory")}</option>
            {categories.map((category) => <option key={category} value={category}>
              {t(`categories.${category}`, { defaultValue: category })}
            </option>)}
          </select>
        </div>
        <StorageFields prefix="asset" locations={locations} locationId={locationId} requireLocation={requireLocation} wine={category === "Wine"} />
        {category === "Wine" && <div className="form-group">
          <label htmlFor="asset-producer">{t("storage.producer")}</label>
          <input id="asset-producer" className="form-control" name="make" />
        </div>}
        <details className="assets-form-details">
          <summary>{t("identityDetails")}</summary>
          {category !== "Wine" && <div className="form-group">
            <label htmlFor="asset-make">{t("make")}</label>
            <input id="asset-make" className="form-control" name="make" />
          </div>}
          <div className="form-group">
            <label htmlFor="asset-model">{t("model")}</label>
            <input id="asset-model" className="form-control" name="model" />
          </div>
          <div className="form-group">
            <label htmlFor="asset-serial-number">{t("serialNumber")}</label>
            <input id="asset-serial-number" className="form-control" name="serialNumber" />
          </div>
        </details>
        {submitError && <p className="error-msg" role="alert">{t(submitError)}</p>}
        <button type="submit" className="btn" disabled={submitError === "registerUncertain"}>
          {submitting ? tCommon("creating") : t("register")}
        </button>
      </fieldset>
    </form>
  );
}
