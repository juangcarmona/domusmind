import { useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { assetsApi, type AssetLocation } from "../../api/assetsApi";
import { useAppSelector } from "../../store/hooks";
import { HomeCameras } from "../chats/homes/HomeCameras";
import { homesApi, type HomeDirectory, type HomeDirectoryEntry } from "../settings/homes/homesApi";
import { ManageHome } from "./ManageHome";
import "./homes-page.css";

export function HomesPage({ manage = false }: { manage?: boolean }) {
  const familyId = useAppSelector(state => state.household.family?.familyId);
  const { homeId } = useParams();
  return familyId ? <HomesDirectory key={familyId} familyId={familyId} homeId={homeId} manage={manage} /> : null;
}

function HomesDirectory({ familyId, homeId, manage }: { familyId: string; homeId?: string; manage: boolean }) {
  const { t } = useTranslation("settings");
  const [directory, setDirectory] = useState<HomeDirectory>();
  const [failed, setFailed] = useState(false);
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    void homesApi.directory(familyId, controller.signal).then(result => {
      if (!controller.signal.aborted) {
        setDirectory(result);
        setFailed(false);
      }
    }).catch(() => { if (!controller.signal.aborted) setFailed(true); });
    return () => controller.abort();
  }, [familyId, attempt]);

  const home = directory?.homes.find(item => item.id === homeId);
  const refresh = () => setAttempt(value => value + 1);

  return <div className="homes-page">
    {homeId && <nav aria-label={t("homes.directory.navigation")} className="homes-breadcrumb">
      <Link to="/homes">{t("homes.title")}</Link>
      {manage && home && <> <span aria-hidden="true">/</span> <Link to={`/homes/${home.id}`}>{home.name}</Link></>}
    </nav>}
    <h1>{home?.name ?? t("homes.title")}</h1>
    {failed ? <p role="alert">{t("homes.loadFailed")}{" "}
      <button type="button" className="c-button c-button--ghost" onClick={refresh}>{t("homes.retry")}</button>
    </p> : !directory ? <p role="status">{t("homes.loading")}</p>
      : !homeId ? <HomeList homes={directory.homes} familyId={familyId} />
      : !home ? <p>{t("homes.directory.notFound")}</p>
      : manage ? directory.canManage ? <ManageHome key={home.id} familyId={familyId} homeId={home.id} onChanged={refresh} />
        : <p>{t("homes.managerRequired")}</p>
      : <HomeOverview key={home.id} home={home} familyId={familyId} canManage={directory.canManage} />}
  </div>;
}

function HomeList({ homes, familyId }: { homes: HomeDirectoryEntry[]; familyId: string }) {
  const { t } = useTranslation("settings");
  const [inventory, setInventory] = useState<AssetLocation[]>();

  useEffect(() => {
    const controller = new AbortController();
    void assetsApi.locations(familyId, controller.signal).then(result => {
      if (!controller.signal.aborted) setInventory(result);
    }).catch(() => undefined);
    return () => controller.abort();
  }, [familyId]);

  return homes.length ? <ul className="home-cards">
    {homes.map(home => {
      const storage = inventory?.filter(location => location.homeId === home.id);
      return <li key={home.id}>
        <article className="home-card">
          <h2><Link to={`/homes/${home.id}`}>{home.name}<span aria-hidden="true">›</span></Link></h2>
          <p>{t(`homes.directory.status.${home.status}`)}
            {home.rooms.length > 0 && <> · {t("homes.directory.roomCount", { count: home.rooms.length })}</>}
          </p>
          <div className="home-card-links">
            <Link to={`/assets?home=${home.id}`} aria-label={t("homes.directory.inventoryNamed", { home: home.name })}>
              {t("homes.directory.inventory")}
            </Link>
            {storage && <span>{t("homes.directory.locationCount", { count: storage.length })}</span>}
          </div>
        </article>
      </li>;
    })}
  </ul> : <p>{t("homes.empty")}</p>;
}

function HomeOverview({ home, familyId, canManage }: { home: HomeDirectoryEntry; familyId: string; canManage: boolean }) {
  const { t } = useTranslation("settings");
  return <>
    <div className="homes-overview-toolbar">
      <p>{t(`homes.directory.status.${home.status}`)}</p>
      <Link to={`/assets?home=${home.id}`}>{t("homes.directory.inventory")}</Link>
      {canManage && <Link className="c-button c-button--ghost" to={`/homes/${home.id}/manage`}>{t("homes.directory.manage")}</Link>}
    </div>
    {home.status === "disconnected" || home.status === "setup" ? <p>{t("homes.directory.pending")}</p>
      : home.status === "closed" ? null : <section aria-labelledby="home-rooms-title">
        <h2 id="home-rooms-title">{t("homes.directory.rooms")}</h2>
        {home.rooms.length ? <ul className="homes-directory">
          {home.rooms.map(room => <li className="homes-room" key={room.name}>
            <strong>{room.name}</strong><span>{t("homes.directory.devices", { count: room.deviceCount })}</span>
          </li>)}
        </ul> : <p>{t("homes.noLocatedDevices")}</p>}
      </section>}
    {home.hasCameras && <HomeCameras familyId={familyId} connectionIds={home.connectionIds} />}
  </>;
}
