import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { Link, useNavigate, useParams, useSearchParams } from "react-router-dom";
import { assetsApi, type AssetLocation, type HouseholdAsset } from "../../api/assetsApi";
import { PageHeader } from "../../components/PageHeader";
import { useAppSelector } from "../../store/hooks";
import { useDocumentsAvailable } from "../documents/useDocumentsAvailable";
import { homesApi, type HomeDirectoryEntry } from "../settings/homes/homesApi";
import { InventoryFilters, RegisterLocation } from "./InventoryControls";
import { AssetDetail } from "./AssetDetail";
import { RegisterAssetForm } from "./RegisterAssetForm";
import "./assets.css";

export function AssetsPage() {
  const familyId = useAppSelector((state) => state.household.family?.familyId);
  return familyId ? <HouseholdAssets key={familyId} familyId={familyId} /> : null;
}

function HouseholdAssets({ familyId }: { familyId: string }) {
  const { t } = useTranslation("assets");
  const { t: tCommon } = useTranslation("common");
  const navigate = useNavigate();
  const documentsAvailable = useDocumentsAvailable(familyId);
  const { assetId } = useParams();
  const [assets, setAssets] = useState<HouseholdAsset[] | null>(null);
  const [error, setError] = useState(false);
  const [requestNumber, setRequestNumber] = useState(0);
  const [params, setParams] = useSearchParams();
  const homeId = params.get("home");
  const locationId = params.get("location") ?? "";
  const search = params.get("q") ?? "";
  const category = params.get("category") ?? "";
  const query = params.size ? `?${params}` : "";
  const [locationData, setLocationData] = useState<AssetLocation[]>();
  const [locationError, setLocationError] = useState(false);
  const [homes, setHomes] = useState<HomeDirectoryEntry[] | null>();
  const activeHome = homes?.find(home => home.id === homeId);

  useEffect(() => {
    const controller = new AbortController();
    void assetsApi.locations(familyId, controller.signal).then(result => {
      if (!controller.signal.aborted) {
        setLocationData(result);
        setLocationError(false);
      }
    }).catch(() => { if (!controller.signal.aborted) setLocationError(true); });
    return () => controller.abort();
  }, [familyId, requestNumber]);

  useEffect(() => {
    const controller = new AbortController();
    void homesApi.directory(familyId, controller.signal).then(result => {
      if (!controller.signal.aborted) setHomes(result.homes);
    }).catch(() => { if (!controller.signal.aborted) setHomes(null); });
    return () => controller.abort();
  }, [familyId, requestNumber]);

  function filter(key: "location" | "q" | "category", value: string) {
    setParams(previous => {
      const next = new URLSearchParams(previous);
      if (value) next.set(key, value);
      else next.delete(key);
      return next;
    }, { replace: true });
  }


  useEffect(() => {
    const controller = new AbortController();
    assetsApi.list(familyId, controller.signal).then(
      (result) => {
        if (controller.signal.aborted) return;
        setAssets((current) => {
          const previous = new Map(current?.map((row) => [row.id, row]));
          return result.map((row) => {
            const recent = previous.get(row.id);
            return recent && recent.revision > row.revision ? recent : row;
          });
        });
        setError(false);
      },
      () => { if (!controller.signal.aborted) setError(true); },
    );
    return () => controller.abort();
  }, [familyId, requestNumber, assetId]);

  function reload() {
    setError(false);
    setRequestNumber((previous) => previous + 1);
  }

  function onRegistered(asset: HouseholdAsset) {
    setAssets((previous) => [...(previous ?? []), asset]);
    navigate(`/assets/${asset.id}${query}`, { replace: true });
  }

  function onChanged(asset: HouseholdAsset) {
    setAssets((current) => current?.map((item) => item.id === asset.id && item.revision <= asset.revision ? asset : item) ?? null);
  }

  const registering = assetId === "new";
  const locations = (locationData ?? [])
    .filter(location => !homeId || location.homeId === homeId)
    .map(location => {
      const houseName = !homeId && homes?.find(home => home.id === location.homeId)?.name;
      return houseName ? { ...location, name: `${location.name} · ${houseName}` } : location;
    });
  const namedLocations = new Map(locations.map(location => [location.id, location]));
  const asset = assets?.find(item => item.id === assetId && (!homeId || !!item.locationId && namedLocations.has(item.locationId)));
  const scoped = assets?.filter(item => !homeId || (item.status === "Active" && !!item.locationId && namedLocations.get(item.locationId)?.homeId === homeId));
  const categories = [...new Set(scoped?.map(item => item.category))].sort();
  const categoryLabel = (category: string) => t(`categories.${category}`, { defaultValue: category });
  const term = searchable(search.trim());
  const visible = scoped?.filter(item => (!locationId || item.locationId === locationId) && (!category || item.category === category)
    && searchable([item.name, item.make, item.model, categoryLabel(item.category), item.storage?.placement, item.storage?.vintage,
      item.locationId ? namedLocations.get(item.locationId)?.name : null].filter(value => value != null).join(" ")).includes(term));
  const statusLabel = (status: HouseholdAsset["status"]) => t(status === "Archived" ? "archived" : "active");

  if (homeId && ((homes !== undefined && !activeHome) || locationError)) return <section className="assets-surface">
    <PageHeader title={t("title")} actions={<Link to="/homes">{t("storage.backHomes")}</Link>} />
    <div className="assets-body" role="alert">
      <p>{t("storage.homeUnavailable")}</p>
      <button className="btn btn-ghost" type="button" onClick={reload}>{t("retry")}</button>
    </div>
  </section>;
  if (homeId && (!activeHome || !locationData)) return <p role="status">{tCommon("loading")}</p>;

  return (
    <section className="assets-surface">
      <PageHeader title={activeHome ? t("storage.homeTitle", { home: activeHome.name }) : t("title")} actions={
        <div className="assets-actions">
          {activeHome && <Link to={`/homes/${activeHome.id}`}>{t("storage.backHome", { home: activeHome.name })}</Link>}
          {!assetId && assets && !error && (!homeId || locations.length > 0) && <Link className="btn" to={`/assets/new${query}`}>{t("add")}</Link>}
        </div>
      } />
      <div className={assetId ? "assets-body assets-body--open" : "assets-body"}>
        {!registering && error && <div role="alert">
          <p>{t("loadError")}</p>
          <button type="button" className="btn btn-ghost" onClick={reload}>{t("retry")}</button>
        </div>}
        {!registering && !error && !assets && <p role="status">{tCommon("loading")}</p>}
        {!error && assets && <div className="assets-list">
          {!assetId && <>
            <InventoryFilters locations={locations} categories={categories} locationId={locationId}
              search={search} category={category} onFilter={filter} />
            {locationData && <RegisterLocation key={homeId ?? "household"} familyId={familyId} homeId={homeId}
              onCreated={location => {
                setLocationData(current => [...(current ?? []), location].sort((a, b) => a.name.localeCompare(b.name)));
                filter("location", location.id);
              }} />}
            {locationError && <p role="status">{t("storage.locationsUnavailable")}</p>}
          </>}
          {!visible?.length && <p className="assets-muted">{homeId && !locations.length ? t("storage.addLocationFirst")
            : locationId || search || category ? t("noMatches") : t("empty")}</p>}
          <ul className="assets-rows">
            {visible?.map((item) => <li key={item.id}>
              <Link to={`/assets/${item.id}${query}`} aria-current={item.id === assetId ? "page" : undefined}>
                <span>{item.name}</span>
                <span className="assets-muted">
                  {[categoryLabel(item.category),
                    item.locationId ? namedLocations.get(item.locationId)?.name : null, item.storage?.placement,
                    item.storage?.quantity != null ? t(item.category === "Wine" ? "storage.bottleCount" : "storage.unitCount", { count: item.storage.quantity }) : null,
                    item.storage?.vintage,
                    item.status === "Archived" ? statusLabel(item.status) : null,
                  ].filter(value => value != null).join(" · ")}
                </span>
              </Link>
            </li>)}
          </ul>
        </div>}
        {assetId && <div className="assets-detail">
          <Link className="btn btn-ghost assets-back" to={`/assets${query}`}>{t("back")}</Link>
          {registering && homeId && !locations.length && <p>{t("storage.addLocationFirst")}</p>}
          {registering && (!homeId || locations.length > 0) && <>
            <h2>{t("add")}</h2>
            <RegisterAssetForm familyId={familyId} onRegistered={onRegistered}
              locations={locations} locationId={locationId || (homeId && locations.length === 1 ? locations[0]?.id : undefined)}
              requireLocation={!!homeId} />
          </>}
          {!registering && !error && assets && (asset ?
            <AssetDetail key={asset.id} familyId={familyId} asset={asset} locations={locationData ? locations : undefined} documentsAvailable={documentsAvailable}
              onChanged={onChanged} /> : <p>{t("notFound")}</p>)}
        </div>}
      </div>
    </section>
  );
}

function searchable(value: string) {
  return value.normalize("NFD").replace(/\p{M}/gu, "").toLocaleLowerCase();
}
