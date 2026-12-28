import { useState } from "react";
import { useTranslation } from "react-i18next";
import type { ApiError } from "../../../api/request";
import { HomeBatchClassification } from "./HomeBatchClassification";
import { HomeEntitySettings } from "./HomeEntitySettings";
import { homesApi, type HomeConnection, type HomeDisclosure } from "./homesApi";
import "./homes.css";

type HomeSettingsCardProps = {
  familyId: string;
  home: HomeConnection;
  disclosure: HomeDisclosure;
  refresh: () => void;
  review?: { entityId: string; room?: string; kind?: string };
};

export function HomeSettingsCard({ familyId, home, disclosure, refresh, review }: HomeSettingsCardProps) {
  const { t } = useTranslation("settings");
  const [confirm, setConfirm] = useState<"open" | "close">();
  const [acknowledged, setAcknowledged] = useState<string>();
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState<"saved" | "changed" | "failed">();

  async function change(operation: () => Promise<void>) {
    if (busy) return;
    setBusy(true);
    setMessage(undefined);
    try {
      await operation();
      refresh();
      setConfirm(undefined);
      setAcknowledged(undefined);
      setMessage("saved");
    } catch (error) {
      const status = (error as ApiError).status;
      setMessage(status === 409 ? "changed" : "failed");
      if (status === 409) {
        setAcknowledged(undefined);
        refresh();
      }
    } finally { setBusy(false); }
  }

  const target = review ? home.entities.find(entity => entity.entityId === review.entityId && !entity.restricted) : undefined;
  const rooms = home.entities.reduce((grouped, entity) => {
    if (!entity.room) return grouped;
    const room = grouped.get(entity.room) ?? [];
    room.push(entity);
    return grouped.set(entity.room, room);
  }, new Map<string, HomeConnection["entities"]>());
  const sortedRooms = [...rooms].sort(([first], [second]) => first.localeCompare(second));
  const unassigned = home.entities.filter(entity => !entity.room && !entity.restricted);
  const excluded = home.entities.filter(entity => !entity.room && entity.restricted);
  const renderEntity = (entity: HomeSettingsCardProps["home"]["entities"][number], focused = false) => (
    <HomeEntitySettings key={`${entity.entityId}:${home.revision}`} familyId={familyId} homeId={home.id}
      entity={entity} revision={home.revision} opened={home.openedToFamily} busy={busy} change={change}
      proposal={focused ? { room: review?.room, kind: review?.kind } : undefined} />
  );

  return <article className="homes-card" aria-labelledby={`home-${home.id}`}>
    <header>
      <h3 id={`home-${home.id}`} tabIndex={-1}>{home.name}</h3>
      <span>{t(home.openedToFamily ? "homes.opened" : "homes.closed")}</span>
    </header>
    {confirm === "open" && <section className="home-disclosure" aria-label={t("homes.disclosure")}>
      <h4>{t("homes.disclosure")}</h4>
      <ul>{disclosure.statements.map(statement => <li key={statement}>{statement}</li>)}</ul>
      <label className="home-checkbox"><input type="checkbox" checked={acknowledged === disclosure.revision}
        onChange={event => setAcknowledged(event.target.checked ? disclosure.revision : undefined)} />{t("homes.acknowledge")}</label>
    </section>}
    <div className="homes-actions">
      {confirm ? <>
        <button type="button" className="c-button" disabled={busy || (confirm === "open" && acknowledged !== disclosure.revision)}
          onClick={() => { void change(() => confirm === "close" ? homesApi.close(familyId, home.id)
            : homesApi.open(familyId, home.id, disclosure.revision)); }}>
          {t(confirm === "close" ? "homes.confirmClose" : home.openedToFamily ? "homes.confirmReview" : "homes.confirmOpen")}
        </button>
        <button type="button" className="c-button c-button--ghost" disabled={busy}
          onClick={() => { setConfirm(undefined); setAcknowledged(undefined); }}>{t("homes.cancel")}</button>
      </> : <>
        <button type="button" className="c-button c-button--ghost" disabled={busy}
          onClick={() => setConfirm(home.openedToFamily ? "close" : "open")}>
          {t(home.openedToFamily ? "homes.close" : "homes.open")}
        </button>
        {home.openedToFamily && home.disclosureCurrent === false && <button type="button" className="c-button c-button--ghost"
          disabled={busy} onClick={() => setConfirm("open")}>{t("homes.reviewAccess")}</button>}
      </>}
    </div>
    {message && <p role={message === "saved" ? "status" : "alert"}>{t(`homes.${message}`)}</p>}
    {review ? <section className="home-entities" aria-label={t("homes.setupReview")}>
      <h4>{t("homes.setupReview")}</h4>
      {target ? renderEntity(target, true) : <p>{t("homes.setupUnavailable")}</p>}
    </section> : <section className="home-entities" aria-label={t("homes.entities")}>
      <h4>{t("homes.entities")}</h4>
      <HomeBatchClassification familyId={familyId} home={home} busy={busy} change={change} />
      {sortedRooms.length > 0 ? sortedRooms.map(([room, entities]) => <section key={room} className="home-device-room">
        <h5>{room}</h5>
        {entities.map(entity => renderEntity(entity))}
      </section>) : <p>{t("homes.noLocatedDevices")}</p>}
      {unassigned.length > 0 && <details className="home-unassigned">
        <summary>{t("homes.connectionInventory", { count: unassigned.length })}</summary>
        <p>{t("homes.connectionInventoryDescription")}</p>
        {unassigned.map(entity => renderEntity(entity))}
      </details>}
      {excluded.length > 0 && <details className="home-unassigned">
        <summary>{t("homes.excludedConnectionInventory", { count: excluded.length })}</summary>
        {excluded.map(entity => renderEntity(entity))}
      </details>}
    </section>}
  </article>;
}
