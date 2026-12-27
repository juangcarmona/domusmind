import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import type { ApiError } from "../../../api/request";
import { useAppSelector } from "../../../store/hooks";
import { OperatorHomeSettings } from "./OperatorHomeSettings";
import { HomeBatchClassification } from "./HomeBatchClassification";
import { HomeEntitySettings } from "./HomeEntitySettings";
import { homesApi, type HomeConnection, type HomeDisclosure } from "./homesApi";
import "./homes.css";

export function HomesSettingsSection() {
  const familyId = useAppSelector(state => state.household.family?.familyId);
  return familyId ? <HomesSettings key={familyId} familyId={familyId} /> : null;
}

function HomesSettings({ familyId }: { familyId: string }) {
  const { t } = useTranslation("settings");
  const [overview, setOverview] = useState<Awaited<ReturnType<typeof homesApi.list>>>();
  const [issue, setIssue] = useState<number>();
  const [revision, setRevision] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    void homesApi.list(familyId, controller.signal).then(result => {
      if (!controller.signal.aborted) {
        setOverview(result);
        setIssue(undefined);
      }
    }).catch((error: ApiError) => { if (!controller.signal.aborted) setIssue(error.status ?? 500); });
    return () => controller.abort();
  }, [familyId, revision]);

  return <section className="homes-settings" aria-labelledby="homes-settings-title">
    <h2 className="settings-section-title" id="homes-settings-title">{t("homes.title")}</h2>
    {issue === 403 ? <p>{t("homes.managerRequired")}</p> : issue ? <div role="alert">
      {t("homes.loadFailed")}{" "}
      <button type="button" className="c-button c-button--ghost" onClick={() => setRevision(value => value + 1)}>
        {t("homes.retry")}
      </button>
    </div> : !overview ? <p role="status">{t("homes.loading")}</p>
      : overview.homes.length === 0 ? <p>{t("homes.empty")}</p>
      : overview.homes.map(home => <HomeSettingsCard key={home.id} familyId={familyId}
        home={home} disclosure={overview.disclosure} refresh={() => setRevision(value => value + 1)} />)}
    <OperatorHomeSettings householdHomes={overview?.homes} familyId={familyId} onChanged={() => setRevision(value => value + 1)} />
  </section>;
}

type HomeSettingsCardProps = {
  familyId: string;
  home: HomeConnection;
  disclosure: HomeDisclosure;
  refresh: () => void;
};

function HomeSettingsCard({ familyId, home, disclosure, refresh }: HomeSettingsCardProps) {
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

  const located = home.entities.filter(entity => entity.room);
  const unassigned = home.entities.filter(entity => !entity.room && !entity.restricted);
  const excluded = home.entities.filter(entity => !entity.room && entity.restricted);
  const renderEntity = (entity: HomeSettingsCardProps["home"]["entities"][number]) => (
    <HomeEntitySettings key={`${entity.entityId}:${home.revision}`} familyId={familyId} homeId={home.id}
      entity={entity} revision={home.revision} opened={home.openedToFamily} busy={busy} change={change} />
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
    <section className="home-entities" aria-label={t("homes.entities")}>
      <h4>{t("homes.entities")}</h4>
      <HomeBatchClassification familyId={familyId} home={home} busy={busy} change={change} />
      {located.length > 0 ? located.map(renderEntity) : <p>{t("homes.noLocatedDevices")}</p>}
      {unassigned.length > 0 && <details className="home-unassigned">
        <summary>{t("homes.connectionInventory", { count: unassigned.length })}</summary>
        <p>{t("homes.connectionInventoryDescription")}</p>
        {unassigned.map(renderEntity)}
      </details>}
      {excluded.length > 0 && <details className="home-unassigned">
        <summary>{t("homes.excludedConnectionInventory", { count: excluded.length })}</summary>
        {excluded.map(renderEntity)}
      </details>}
    </section>
  </article>;
}
