import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { Link, useNavigate, useParams } from "react-router-dom";
import { assetsApi, type HouseholdAsset } from "../../api/assetsApi";
import { PageHeader } from "../../components/PageHeader";
import { useAppSelector } from "../../store/hooks";
import { useDocumentsAvailable } from "../documents/useDocumentsAvailable";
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
  const [search, setSearch] = useState("");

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
    setSearch("");
    navigate(`/assets/${asset.id}`, { replace: true });
  }

  function onChanged(asset: HouseholdAsset) {
    setAssets((current) => current?.map((item) => item.id === asset.id && item.revision <= asset.revision ? asset : item) ?? null);
  }

  const registering = assetId === "new";
  const asset = assets?.find((item) => item.id === assetId);
  const visible = assets?.filter((item) => item.name.toLocaleLowerCase().includes(search.trim().toLocaleLowerCase()));
  const categoryLabel = (category: string) => t(`categories.${category}`, { defaultValue: category });
  const statusLabel = (status: HouseholdAsset["status"]) => t(status === "Archived" ? "archived" : "active");

  return (
    <section className="assets-surface">
      <PageHeader title={t("title")} actions={
        !assetId && assets && !error && <Link className="btn" to="/assets/new">{t("add")}</Link>
      } />
      <div className={assetId ? "assets-body assets-body--open" : "assets-body"}>
        {!registering && error && <div role="alert">
          <p>{t("loadError")}</p>
          <button type="button" className="btn btn-ghost" onClick={reload}>{t("retry")}</button>
        </div>}
        {!registering && !error && !assets && <p role="status">{tCommon("loading")}</p>}
        {!error && assets && <div className="assets-list">
          {assets.length > 0 && <div className="form-group">
            <label htmlFor="assets-search">{t("search")}</label>
            <input id="assets-search" className="form-control" type="search" value={search}
              onChange={(event) => setSearch(event.target.value)} />
          </div>}
          {!visible?.length && <p className="assets-muted">{assets.length ? t("noMatches") : t("empty")}</p>}
          <ul className="assets-rows">
            {visible?.map((item) => <li key={item.id}>
              <Link to={`/assets/${item.id}`} aria-current={item.id === assetId ? "page" : undefined}>
                <span>{item.name}</span>
                <span className="assets-muted">
                  {categoryLabel(item.category)}{item.status === "Archived" && ` · ${statusLabel(item.status)}`}
                </span>
              </Link>
            </li>)}
          </ul>
        </div>}
        {assetId && <div className="assets-detail">
          <Link className="btn btn-ghost assets-back" to="/assets">{t("back")}</Link>
          {registering && <>
            <h2>{t("add")}</h2>
            <RegisterAssetForm familyId={familyId} onRegistered={onRegistered} />
          </>}
          {!registering && !error && assets && (asset ?
            <AssetDetail key={asset.id} familyId={familyId} asset={asset} documentsAvailable={documentsAvailable}
              onChanged={onChanged} /> : <p>{t("notFound")}</p>)}
        </div>}
      </div>
    </section>
  );
}
