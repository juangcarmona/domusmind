import { useEffect, useRef, useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import type { ApiError } from "../../../api/request";
import { operatorHomesApi, type OperatorHome, type RegistrableHome } from "./operatorHomesApi";
import { OperatorConnection } from "./OperatorConnection";
import type { HomeConnection } from "./homesApi";

export function OperatorHomeSettings({ familyId, householdHomes, onChanged }: {
  familyId: string; householdHomes?: HomeConnection[]; onChanged: () => void;
}) {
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

  const afterRefresh = useRef<Array<() => void>>([]);

  function refresh(onReady?: () => void) {
    if (onReady) afterRefresh.current.push(onReady);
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
    }).catch((error: ApiError) => {
      if (!controller.signal.aborted) setFailure(error.status ?? 500);
    }).finally(() => {
      if (!controller.signal.aborted) {
        for (const complete of afterRefresh.current.splice(0)) complete();
      }
    });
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
      <button type="button" className="c-button c-button--ghost" onClick={() => refresh()}>{t("homes.retry")}</button>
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
      {connections?.map(home => <OperatorConnection key={home.id} home={home} familyId={familyId}
        householdHome={householdHomes?.find(candidate => candidate.id === home.id)} refresh={refresh} />)}
    </>}
  </section>;
}
