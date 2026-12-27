import { useState } from "react";
import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import type { ApiError } from "../../../api/request";
import { operatorHomesApi, type OperatorHome } from "./operatorHomesApi";
import { HomeServicePreview } from "./HomeServicePreview";
import type { HomeConnection } from "./homesApi";

type HomeAction = "review" | "reviewCatalogue" | "reviewCamera" | "reviewAreas" | "reviewAreaLabels" | "verifyCamera" | "verify" | "assign" | "enable" | "disable";

export function OperatorConnection({ home, familyId, householdHome, refresh }: {
  home: OperatorHome; familyId: string; householdHome?: HomeConnection; refresh: (onReady?: () => void) => void;
}) {
  const { t } = useTranslation("settings");
  const [probe, setProbe] = useState("");
  const [discovered, setDiscovered] = useState<string[]>();
  const [refreshing, setRefreshing] = useState(false);
  const [cameraProbe, setCameraProbe] = useState("");
  const [confirm, setConfirm] = useState<HomeAction>();
  const [working, setWorking] = useState(false);
  const [result, setResult] = useState<"saved" | "failed" | "changed">();
  const definition = home.readState.observedDefinitionHash;
  const reviewed = !!definition && home.readState.authorized && definition === home.readState.reviewedDefinitionHash;

  const catalogueDefinition = home.catalogue?.observedDefinitionHash;
  const catalogueReviewed = !!catalogueDefinition && home.catalogue.authorized &&
    catalogueDefinition === home.catalogue.reviewedDefinitionHash;

  const cameraDefinition = home.camera?.observedDefinitionHash;
  const cameraReviewed = !!cameraDefinition && !!home.camera?.authorized &&
    cameraDefinition === home.camera.reviewedDefinitionHash;
  const cameraIds = discovered?.filter(id => id.startsWith("camera.")) ?? [];
  const stateIds = discovered?.filter(id => !id.startsWith("camera.")) ?? [];

  async function discover() {
    if (working) return;
    setWorking(true);
    setResult(undefined);
    try {
      const catalogue = await operatorHomesApi.discover(home.id, home.revision);
      setDiscovered(catalogue.verified ? catalogue.entityIds : undefined);
      if (catalogue.verified) {
        const firstSensor = catalogue.entityIds.find(id => id.startsWith("sensor."));
        const firstState = catalogue.entityIds.find(id => !id.startsWith("camera."));
        setProbe(current => catalogue.entityIds.includes(current) ? current : firstSensor ?? firstState ?? "");
      }
      setResult(catalogue.verified ? "saved" : "failed");
      setRefreshing(true);
      refresh(() => setRefreshing(false));
    } catch (error) {
      setDiscovered(undefined);
      const stale = (error as ApiError).status === 409;
      setResult(stale ? "changed" : "failed");
      if (stale) refresh();
    } finally { setWorking(false); }
  }

  async function apply(action: HomeAction) {
    if (working) return;
    setWorking(true);
    setResult(undefined);
    try {
      switch (action) {
        case "review":
          if (!definition) return;
          await operatorHomesApi.review(home.id, definition, home.revision);
          break;
        case "reviewCatalogue":
          if (!catalogueDefinition) return;
          await operatorHomesApi.reviewCatalogue(home.id, catalogueDefinition, home.revision);
          break;
        case "reviewAreas": {
          const areasDefinition = home.areas?.observedDefinitionHash;
          if (!areasDefinition) return;
          await operatorHomesApi.reviewAreas(home.id, areasDefinition, home.revision);
          break;
        }
        case "reviewAreaLabels": {
          const definition = home.areaLabels?.observedDefinitionHash;
          if (!definition) return;
          await operatorHomesApi.reviewAreaLabels(home.id, definition, home.revision);
          break;
        }
        case "reviewCamera":
          if (!cameraDefinition) return;
          await operatorHomesApi.reviewCamera(home.id, cameraDefinition, home.revision);
          break;
        case "verify":
        case "verifyCamera": {
          const check = action === "verifyCamera"
            ? await operatorHomesApi.verifyCamera(home.id, cameraProbe.trim(), home.revision)
            : await operatorHomesApi.verify(home.id, probe.trim(), home.revision);
          setResult(check.verified ? "saved" : "failed");
          setConfirm(undefined);
          setRefreshing(true);
          refresh(() => setRefreshing(false));
          return;
        }
        case "assign":
          await operatorHomesApi.assign(home.id, familyId);
          break;
        case "enable":
        case "disable":
          await operatorHomesApi.enable(home.id, action === "enable", home.revision);
      }
      setResult("saved");
      setConfirm(undefined);
      setRefreshing(true);
      refresh(() => setRefreshing(false));
    } catch (error) {
      const stale = (error as ApiError).status === 409;
      setResult(stale ? "changed" : "failed");
      if (stale) refresh();
    } finally { setWorking(false); }
  }

  const busy = working || refreshing;
  const assignedHere = home.assignedFamilyId === familyId;
  const next = !home.configured ? "missing"
    : catalogueDefinition && !catalogueReviewed ? "reviewCatalogue"
    : (catalogueReviewed && !home.catalogue.verified) || (!home.readState.verified && catalogueReviewed && !discovered) ? "discover"
    : !home.readState.verified && stateIds.length === 0 && catalogueReviewed ? "noReadableEntities"
    : definition && !reviewed ? "review"
    : !home.readState.verified ? "verify"
    : !home.assignedFamilyId ? "assign"
    : !assignedHere ? "otherHousehold"
    : !home.enabled ? "enable"
    : "householdAccess";
  const setupAction = next === "reviewCatalogue" || next === "review" || next === "verify" || next === "assign" || next === "enable" ? next : undefined;
  const householdStep = householdHome?.openedToFamily
    ? householdHome.entities.some(entity => entity.readable) ? "manageAccess" : "classifySensor"
    : "openAccess";
  const cameraAction = cameraDefinition && !cameraReviewed ? "reviewCamera" : cameraReviewed ? "verifyCamera" : undefined;

  function actionControl(action: HomeAction) {
    return confirm === action ? <div className="homes-actions">
      <button type="button" className="c-button" disabled={busy || (action === "verify" && !probe.trim()) || (action === "verifyCamera" && !cameraProbe.trim())}
        onClick={() => { void apply(action); }}>{t(`homes.operator.actions.${action}.confirm`)}</button>
      <button type="button" className="c-button c-button--ghost" disabled={busy} onClick={() => setConfirm(undefined)}>{t("homes.cancel")}</button>
    </div> : <button type="button" className="c-button c-button--ghost"
      disabled={busy || (action === "verify" && !probe.trim()) || (action === "verifyCamera" && !cameraProbe.trim())}
      onClick={() => setConfirm(action)}>{t(`homes.operator.actions.${action}.label`)}</button>;
  }

  return <details className="home-entity">
    <summary><strong>{home.name}</strong></summary>
    <div className="home-setup">
      {next === "missing" && <p>{t("homes.operator.connectionUnavailable")}</p>}
      {next === "otherHousehold" && <p>{t("homes.operator.otherHousehold")}</p>}
      {next === "noReadableEntities" && <p>{t("homes.operator.noReadableEntities")}</p>}
      {(next === "discover" || next === "noReadableEntities") &&
        <button type="button" className="c-button" disabled={busy} onClick={() => { void discover(); }}>{t("homes.operator.discover")}</button>}
      {next === "verify" && <label className="home-entity-form">
        {t("homes.operator.catalogueEntity")}
        {stateIds.length ? <select value={probe} onChange={event => {
          setProbe(event.target.value);
          setConfirm(undefined);
        }}>
          <option value="">{t("homes.operator.catalogueSelect")}</option>
          {stateIds.map(id => <option key={id} value={id}>{id}</option>)}
        </select> : <input value={probe} maxLength={255} onChange={event => {
          setProbe(event.target.value);
          setConfirm(undefined);
        }} />}
      </label>}
      {setupAction && actionControl(setupAction)}
      {next === "householdAccess" && <Link className="c-button c-button--ghost" to={`/homes/${home.homeId}/manage`}>
        {t(`homes.operator.${householdStep}`)}
      </Link>}
      {result && <p role={result === "saved" ? "status" : "alert"}>{t(`homes.${result}`)}</p>}
    </div>
    {home.configured && <details className="home-entity">
      <summary>{t("homes.operator.camerasAndServices")}</summary>
      {cameraReviewed && <label className="home-entity-form">
        {t("homes.operator.cameraProbe")}
        {cameraIds.length ? <select value={cameraProbe} onChange={event => {
          setCameraProbe(event.target.value);
          setConfirm(undefined);
        }}>
          <option value="">{t("homes.operator.catalogueSelect")}</option>
          {cameraIds.map(id => <option key={id} value={id}>{id}</option>)}
        </select> : <input value={cameraProbe} placeholder="camera.example" maxLength={255} onChange={event => {
          setCameraProbe(event.target.value);
          setConfirm(undefined);
        }} />}
      </label>}
      {cameraAction && <div className="home-setup">
        {cameraReviewed && <p className="home-entity-reason">{t("homes.operator.cameraHint")}</p>}
        {actionControl(cameraAction)}
      </div>}
      <HomeServicePreview key={home.revision} home={home} />
    </details>}
    <details className="home-entity">
      <summary>{t("homes.operator.connectionDetails")}</summary>
      <dl className="home-connection-state">
        {Object.entries({ configured: home.configured, enabled: home.enabled, authorized: reviewed,
          verified: home.readState.verified, catalogueAuthorized: catalogueReviewed, catalogueVerified: home.catalogue?.verified,
          cameraAuthorized: cameraReviewed, cameraVerified: home.camera?.verified }).map(([label, status]) =>
          <div key={label}><dt>{t(`homes.operator.${label}`)}</dt><dd>{t(status ? "homes.operator.yes" : "homes.operator.no")}</dd></div>)}
      </dl>
      {home.configured && home.areas?.observedDefinitionHash && !home.areas.authorized &&
        <div className="home-setup">{actionControl("reviewAreas")}</div>}
      {home.configured && home.areas?.authorized && home.areaLabels?.observedDefinitionHash && !home.areaLabels.authorized &&
        <div className="home-setup">{actionControl("reviewAreaLabels")}</div>}
      {home.configured && catalogueReviewed && <button type="button" className="c-button c-button--ghost"
        disabled={busy} onClick={() => { void discover(); }}>{t("homes.operator.refreshCatalogue")}</button>}
      {home.configured && reviewed && home.readState.verified && <div className="home-setup">
        <label className="home-entity-form">{t("homes.operator.probe")}<input value={probe} maxLength={255} onChange={event => {
          setProbe(event.target.value);
          setConfirm(undefined);
        }} /></label>
        {actionControl("verify")}
      </div>}
      {home.enabled && <div className="home-setup">{actionControl("disable")}</div>}
    </details>
  </details>;
}
