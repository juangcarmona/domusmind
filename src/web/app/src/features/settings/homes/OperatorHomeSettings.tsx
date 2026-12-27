import { useEffect, useRef, useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import type { ApiError } from "../../../api/request";
import { operatorHomesApi, type OperatorHome, type RegistrableHome } from "./operatorHomesApi";
import { HomeServicePreview } from "./HomeServicePreview";

export function OperatorHomeSettings({ familyId, onChanged }: { familyId: string; onChanged: () => void }) {
  const { t } = useTranslation("settings");
  const [connections, setConnections] = useState<OperatorHome[]>();
  const [registrable, setRegistrable] = useState<RegistrableHome[]>([]);
  const [revision, setRevision] = useState(0);
  const [failure, setFailure] = useState<number>();
  const [connectionId, setConnectionId] = useState("");
  const [name, setName] = useState("");
  const [registering, setRegistering] = useState(false);
  const [registerFailed, setRegisterFailed] = useState(false);
  const enrollment = useRef<{ id: string; home: string } | undefined>(undefined);

  function refresh() {
    setRevision(value => value + 1);
    onChanged();
  }

  useEffect(() => {
    const controller = new AbortController();
    void Promise.all([operatorHomesApi.list(controller.signal), operatorHomesApi.registrable(controller.signal)]).then(([homes, mappings]) => {
      if (!controller.signal.aborted) {
        setFailure(undefined);
        setConnections(homes);
        setRegistrable(mappings);
        setConnectionId(current => mappings.some(mapping => mapping.id === current) ? current : "");
      }
    }).catch((error: ApiError) => { if (!controller.signal.aborted) setFailure(error.status ?? 500); });
    return () => controller.abort();
  }, [revision]);

  async function register(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (registering || !registrable.some(mapping => mapping.id === connectionId) || !name.trim()) return;
    if (enrollment.current?.id !== connectionId) enrollment.current = { id: connectionId, home: crypto.randomUUID() };
    setRegistering(true);
    setRegisterFailed(false);
    try {
      await operatorHomesApi.register(connectionId, enrollment.current.home, name.trim());
      setConnectionId("");
      setName("");
      refresh();
    } catch (error) {
      setRegisterFailed(true);
      if ((error as ApiError).status === 409) refresh();
    }
    finally { setRegistering(false); }
  }

  if (failure === 403 || failure === 401 || (!connections && !failure)) return null;
  return <section className="homes-card" aria-labelledby="operator-homes-title">
    <h3 id="operator-homes-title">{t("homes.operator.title")}</h3>
    {failure ? <div role="alert">{t("homes.loadFailed")}{" "}
      <button type="button" className="c-button c-button--ghost" onClick={refresh}>{t("homes.retry")}</button>
    </div> : <>
      <details className="home-entity">
        <summary>{t("homes.operator.register")}</summary>
        {registrable.length ? <form className="home-entity-form" onSubmit={event => { void register(event); }}>
          <label>{t("homes.operator.connectionLabel")}<select value={connectionId} required
            disabled={registering} onChange={event => {
              const selected = registrable.find(mapping => mapping.id === event.target.value);
              setConnectionId(event.target.value);
              setName(current => current || selected?.label || "");
            }}>
            <option value="">{t("homes.operator.selectConnection")}</option>
            {registrable.map((mapping, index) => <option key={mapping.id} value={mapping.id}>
              {mapping.label && registrable.filter(candidate => candidate.label === mapping.label).length === 1
                ? mapping.label : t("homes.operator.connectionFallback", { index: index + 1, label: mapping.label || "Home Assistant" })}
            </option>)}
          </select></label>
          <label>{t("homes.operator.name")}<input value={name} required maxLength={200} onChange={event => setName(event.target.value)} /></label>
          <div><button className="c-button" type="submit" disabled={registering}>{t("homes.operator.register")}</button></div>
        </form> : <p>{t("homes.operator.noRegistrableConnections")}</p>}
        {registerFailed && <p role="alert">{t("homes.operator.registrationFailed")}</p>}
      </details>
      {connections?.map(home => <OperatorConnection key={home.id} home={home} familyId={familyId} refresh={refresh} />)}
    </>}
  </section>;
}

type HomeAction = "review" | "reviewCatalogue" | "reviewCamera" | "verifyCamera" | "verify" | "assign" | "enable" | "disable";

function OperatorConnection({ home, familyId, refresh }: { home: OperatorHome; familyId: string; refresh: () => void }) {
  const { t } = useTranslation("settings");
  const [probe, setProbe] = useState("");
  const [discovered, setDiscovered] = useState<string[]>();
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
      setResult(catalogue.verified ? "saved" : "failed");
      refresh();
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
          refresh();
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
      refresh();
    } catch (error) {
      const stale = (error as ApiError).status === 409;
      setResult(stale ? "changed" : "failed");
      if (stale) refresh();
    } finally { setWorking(false); }
  }

  return <details className="home-entity">
    <summary><strong>{home.name}</strong></summary>
    <dl className="home-connection-state">
      <div><dt>{t("homes.operator.configured")}</dt><dd>{t(home.configured ? "homes.operator.yes" : "homes.operator.no")}</dd></div>
      <div><dt>{t("homes.operator.enabled")}</dt><dd>{t(home.enabled ? "homes.operator.yes" : "homes.operator.no")}</dd></div>
      <div><dt>{t("homes.operator.authorized")}</dt><dd>{t(reviewed ? "homes.operator.yes" : "homes.operator.no")}</dd></div>
      <div><dt>{t("homes.operator.verified")}</dt><dd>{t(home.readState.verified ? "homes.operator.yes" : "homes.operator.no")}</dd></div>
      {home.catalogue && <>
        <div><dt>{t("homes.operator.catalogueAuthorized")}</dt><dd>{t(catalogueReviewed ? "homes.operator.yes" : "homes.operator.no")}</dd></div>
        <div><dt>{t("homes.operator.catalogueVerified")}</dt><dd>{t(catalogueReviewed && home.catalogue.verified ? "homes.operator.yes" : "homes.operator.no")}</dd></div>
      </>}
      {home.camera && <>
        <div><dt>{t("homes.operator.cameraAuthorized")}</dt><dd>{t(cameraReviewed ? "homes.operator.yes" : "homes.operator.no")}</dd></div>
        <div><dt>{t("homes.operator.cameraVerified")}</dt><dd>{t(cameraReviewed && home.camera.verified ? "homes.operator.yes" : "homes.operator.no")}</dd></div>
      </>}
    </dl>
    {home.configured && catalogueReviewed && discovered?.length === 0 && <p>{t("homes.operator.catalogueEmpty")}</p>}
    {home.configured && catalogueReviewed && stateIds.length > 0 && <label className="home-entity-form">
        {t("homes.operator.catalogueEntity")}<select value={stateIds.includes(probe) ? probe : ""}
          onChange={event => setProbe(event.target.value)}>
          <option value="">{t("homes.operator.catalogueSelect")}</option>
          {stateIds.map(id => <option key={id} value={id}>{id}</option>)}
        </select>
      </label>}
    {home.configured && cameraReviewed && <p className="home-entity-reason">{t("homes.operator.cameraHint")}</p>}
    {home.configured && cameraReviewed && <label className="home-entity-form">
      {t("homes.operator.cameraProbe")}
      {cameraIds.length > 0 ? <select value={cameraProbe} onChange={event => setCameraProbe(event.target.value)}>
        <option value="">{t("homes.operator.catalogueSelect")}</option>
        {cameraIds.map(id => <option key={id} value={id}>{id}</option>)}
      </select> : <input value={cameraProbe} placeholder="camera.example" maxLength={255}
        onChange={event => setCameraProbe(event.target.value)} />}
    </label>}
    {home.configured && reviewed && <label className="home-entity-form">
      {t("homes.operator.probe")}<input value={probe} placeholder="sensor.example_temperature"
        maxLength={255} onChange={event => setProbe(event.target.value)} />
    </label>}
    <div className="homes-actions">
      {confirm ? <>
        <button type="button" className="c-button" disabled={working || (confirm === "verify" && !probe.trim()) || (confirm === "verifyCamera" && !cameraProbe.trim())}
          onClick={() => { void apply(confirm); }}>
          {t(`homes.operator.actions.${confirm}.confirm`)}
        </button>
        <button type="button" className="c-button c-button--ghost" disabled={working} onClick={() => setConfirm(undefined)}>
          {t("homes.cancel")}
        </button>
      </> : <>
        {home.configured && catalogueDefinition && !catalogueReviewed && <button type="button" className="c-button c-button--ghost"
          disabled={working} onClick={() => setConfirm("reviewCatalogue")}>{t("homes.operator.actions.reviewCatalogue.label")}</button>}
        {home.configured && catalogueReviewed && <button type="button" className="c-button c-button--ghost"
          disabled={working} onClick={() => { void discover(); }}>{t("homes.operator.discover")}</button>}
        {home.configured && cameraDefinition && !cameraReviewed && <button type="button" className="c-button c-button--ghost"
          disabled={working} onClick={() => setConfirm("reviewCamera")}>{t("homes.operator.actions.reviewCamera.label")}</button>}
        {home.configured && cameraReviewed && <button type="button" className="c-button c-button--ghost"
          disabled={working || !cameraProbe.trim()} onClick={() => setConfirm("verifyCamera")}>{t("homes.operator.actions.verifyCamera.label")}</button>}
        {home.configured && definition && !reviewed && <button type="button" className="c-button c-button--ghost"
          disabled={working} onClick={() => setConfirm("review")}>{t("homes.operator.actions.review.label")}</button>}
        {home.configured && reviewed && <button type="button" className="c-button c-button--ghost"
          disabled={working || !probe.trim()} onClick={() => setConfirm("verify")}>{t("homes.operator.actions.verify.label")}</button>}
        {home.assignedFamilyId === null && <button type="button" className="c-button c-button--ghost"
          disabled={working} onClick={() => setConfirm("assign")}>{t("homes.operator.actions.assign.label")}</button>}
        {(home.enabled || (home.configured && reviewed && home.readState.verified)) &&
          <button type="button" className="c-button c-button--ghost" disabled={working} onClick={() => setConfirm(home.enabled ? "disable" : "enable")}>
            {t(home.enabled ? "homes.operator.actions.disable.label" : "homes.operator.actions.enable.label")}
          </button>}
      </>}
    </div>
    {home.configured && <HomeServicePreview key={home.revision} home={home} />}
    {result && <p role={result === "saved" ? "status" : "alert"}>{t(`homes.${result}`)}</p>}
  </details>;
}
