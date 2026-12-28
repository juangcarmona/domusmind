import { useTranslation } from "react-i18next";
import type { AssetLocation, AssetStorage } from "../../api/assetsApi";

export function StorageFields({ prefix, locations, locationId, storage, wine, requireLocation }: {
  prefix: string;
  locations?: readonly AssetLocation[];
  requireLocation?: boolean;
  locationId?: string | null;
  storage?: AssetStorage | null;
  wine: boolean;
}) {
  const { t } = useTranslation("assets");
  return <>
    {locations && <div className="form-group">
      <label htmlFor={`${prefix}-location`}>{t("storage.location")}</label>
      <select id={`${prefix}-location`} className="form-control" name="locationId" required={requireLocation} defaultValue={locationId ?? ""}>
        <option value="">{t(requireLocation ? "storage.chooseLocation" : "storage.unassigned")}</option>
        {locations.map(location => <option key={location.id} value={location.id}>{location.name}</option>)}
      </select>
    </div>}
    <div className="form-group">
      <label htmlFor={`${prefix}-placement`}>{t("storage.placement")}</label>
      <input id={`${prefix}-placement`} className="form-control" name="placement" maxLength={300}
        defaultValue={storage?.placement ?? ""} placeholder={t("storage.placementExample")} />
    </div>
    <div className="form-group">
      <label htmlFor={`${prefix}-quantity`}>{t(wine ? "storage.bottles" : "storage.quantity")}</label>
      <input id={`${prefix}-quantity`} className="form-control" name="quantity" type="number" min={0} max={1000000}
        defaultValue={storage?.quantity ?? ""} />
    </div>
    {wine && <div className="form-group">
      <label htmlFor={`${prefix}-vintage`}>{t("storage.vintage")}</label>
      <input id={`${prefix}-vintage`} className="form-control" name="vintage" type="number" min={1} max={9999}
        defaultValue={storage?.vintage ?? ""} />
    </div>}
  </>;
}
