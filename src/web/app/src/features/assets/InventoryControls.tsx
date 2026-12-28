import { useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import type { AssetLocation } from "../../api/assetsApi";
import { assetsApi } from "../../api/assetsApi";

export function InventoryFilters({ locations, categories, locationId, search, category, onFilter }: {
  locations: readonly AssetLocation[];
  categories: string[];
  locationId: string;
  search: string;
  category: string;
  onFilter: (name: "location" | "q" | "category", value: string) => void;
}) {
  const { t } = useTranslation("assets");
  return <div className="inventory-filters">
    <div className="form-group">
      <label htmlFor="assets-search">{t("search")}</label>
      <input id="assets-search" className="form-control" type="search" value={search}
        onChange={event => onFilter("q", event.target.value)} />
    </div>
    {locations.length > 0 && <div className="form-group">
      <label htmlFor="assets-location">{t("storage.location")}</label>
      <select id="assets-location" className="form-control" value={locationId}
        onChange={event => onFilter("location", event.target.value)}>
        <option value="">{t("storage.allLocations")}</option>
        {locations.map(location => <option key={location.id} value={location.id}>{location.name}</option>)}
      </select>
    </div>}
    {categories.length > 0 && <div className="form-group">
      <label htmlFor="assets-category-filter">{t("category")}</label>
      <select id="assets-category-filter" className="form-control" value={category}
        onChange={event => onFilter("category", event.target.value)}>
        <option value="">{t("storage.allCategories")}</option>
        {categories.map(value => <option key={value} value={value}>{t(`categories.${value}`, { defaultValue: value })}</option>)}
      </select>
    </div>}
  </div>;
}

export function RegisterLocation({ familyId, homeId, onCreated }: {
  familyId: string;
  homeId: string | null;
  onCreated: (location: AssetLocation) => void;
}) {
  const { t } = useTranslation("assets");
  const [busy, setBusy] = useState(false);
  const [failed, setFailed] = useState(false);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const name = String(new FormData(form).get("name") ?? "").trim();
    if (!name || busy) return;
    setBusy(true);
    setFailed(false);
    try {
      onCreated(await assetsApi.createLocation(familyId, name, homeId));
      form.reset();
    } catch {
      setFailed(true);
    } finally { setBusy(false); }
  }

  return <details className="inventory-location-create">
    <summary>{t("storage.addLocation")}</summary>
    <form onSubmit={submit} className="form-group">
      <label htmlFor="new-inventory-location">{t("storage.locationName")}</label>
      <input id="new-inventory-location" className="form-control" name="name" disabled={busy} required
        maxLength={100} placeholder={t("storage.locationExample")} />
      <div><button className="btn btn-ghost" type="submit" disabled={busy}>{t("storage.saveLocation")}</button></div>
      {failed && <p role="alert">{t("registerError")}</p>}
    </form>
  </details>;
}
