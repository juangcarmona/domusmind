import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { Link, useNavigate, useParams } from "react-router-dom";
import { assetsApi, type HouseholdAsset } from "../../api/assetsApi";
import { PageHeader } from "../../components/PageHeader";
import { useAppSelector } from "../../store/hooks";
import { useDocumentsAvailable } from "../documents/useDocumentsAvailable";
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
        setAssets(result);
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
          {!registering && !error && assets && (asset ? <>
            <h2>{asset.name}</h2>
            <dl>
              <dt>{t("category")}</dt><dd>{categoryLabel(asset.category)}</dd>
              <dt>{t("status")}</dt><dd>{statusLabel(asset.status)}</dd>
              {asset.make && <><dt>{t("make")}</dt><dd>{asset.make}</dd></>}
              {asset.model && <><dt>{t("model")}</dt><dd>{asset.model}</dd></>}
              {asset.serialNumber && <><dt>{t("serialNumber")}</dt><dd>{asset.serialNumber}</dd></>}
              {asset.managementBasis && <><dt>{t("managementBasis")}</dt><dd>{asset.managementBasis}</dd></>}
            </dl>
            {documentsAvailable && <Link to={`/documents?assetId=${asset.id}`}>{t("documents")}</Link>}
          </> : <p>{t("notFound")}</p>)}
        </div>}
      </div>
    </section>
  );
}
