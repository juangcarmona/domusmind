import { useCallback, useEffect, useState, type FormEvent } from "react";
import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import type { ApiError } from "../../../../api/request";
import { MachineSection } from "./MachineSection";
import { maintenanceApi as api, type Machine } from "./maintenanceApi";
import { maintenanceMessages } from "./maintenanceMessages";
import "../../agents.css";
import "./maintenance.css";

/** The machines of the installation. Suricata is offered when this account owns it. */
export function MaintenancePage({ suricata }: { suricata: boolean }) {
  const { i18n } = useTranslation();
  const language = i18n.resolvedLanguage;
  const copy = maintenanceMessages(language);
  const [machines, setMachines] = useState<Machine[]>();
  const [denied, setDenied] = useState(false);
  const [problem, setProblem] = useState<string>();
  const [busy, setBusy] = useState(false);
  const [name, setName] = useState("");

  const load = useCallback(async (signal?: AbortSignal) => {
    try {
      const current = await api.machines(signal);
      if (!signal?.aborted) { setMachines(current); setDenied(false); }
    } catch {
      if (!signal?.aborted) setDenied(true);
    }
  }, []);

  useEffect(() => {
    const controller = new AbortController();
    let next: ReturnType<typeof setTimeout>;
    async function follow() {
      await load(controller.signal);
      if (!controller.signal.aborted) next = setTimeout(() => { void follow(); }, 5000);
    }
    void follow();
    return () => { controller.abort(); clearTimeout(next); };
  }, [load]);

  async function act(action: () => Promise<unknown>) {
    setBusy(true);
    setProblem(undefined);
    try {
      await action();
      await load();
    } catch (error) {
      const code = (error as ApiError).code;
      setProblem(code === "recipe_busy" ? copy.busy : code === "recipe_plan_needed" ? copy.planNeeded : copy.failed);
    } finally { setBusy(false); }
  }

  function register(event: FormEvent) {
    event.preventDefault();
    void act(async () => { await api.register(name.trim()); setName(""); });
  }

  const date = (value: string) => new Date(value).toLocaleString(language, { dateStyle: "short", timeStyle: "short" });
  return <div className="agents-page maintenance-page">
    <header className="agents-page-header"><h2 className="page-title">{copy.title}</h2>{suricata && <Link to="/administration/machines/suricata">Suricata</Link>}</header>
    {!machines ? denied ? <p role="alert">{copy.unavailable}</p> : <p role="status">{copy.loading}</p> : <>
      <p>{copy.scope}</p>
      {problem && <p role="alert">{problem}</p>}
      {machines.length === 0 && <p>{copy.none}</p>}
      {machines.map(machine => <MachineSection key={machine.nodeId} {...{ machine, copy, date, busy, act }} />)}
      <form className="maintenance-add" onSubmit={register}><h2>{copy.add}</h2>
        <label>{copy.machineName} <input value={name} onChange={event => setName(event.target.value)} required pattern="[a-z0-9][a-z0-9.\-]*" maxLength={63} /></label>
        <button type="submit" className="btn" disabled={busy}>{copy.register}</button></form>
    </>}
  </div>;
}
