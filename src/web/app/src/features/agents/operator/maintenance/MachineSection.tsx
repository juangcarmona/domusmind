import { useState, type FormEvent } from "react";
import type { Machine, Run, RunItem } from "./maintenanceApi";
import { maintenanceApi as api } from "./maintenanceApi";
import type { MaintenanceMessages } from "./maintenanceMessages";

type Props = { machine: Machine; copy: MaintenanceMessages; date: (value: string) => string; busy: boolean; act: (action: () => Promise<unknown>) => Promise<void> };

export function MachineSection({ machine, copy, date, busy, act }: Props) {
  const [token, setToken] = useState<string>();
  const [open, setOpen] = useState<{ run: Run; items: RunItem[] }>();
  const enrolled = machine.state === "Enabled";
  const show = (run: Run) => act(async () => setOpen(await api.items(run.id)));

  return <section className="maintenance-machine" aria-labelledby={`machine-${machine.nodeId}`}>
    <header><h2 id={`machine-${machine.nodeId}`}>{machine.name}</h2>
      <p>{machine.state === "Disabled" ? copy.disabled : machine.lastSeenAt ? copy.seen(date(machine.lastSeenAt)) : copy.never}</p></header>
    {machine.state === "Configured" && <div>
      <button type="button" className="btn" disabled={busy} onClick={() => act(async () => setToken((await api.enrolment(machine.nodeId)).token))}>{copy.token}</button>
      {token && <p role="status">{copy.tokenHelp} <code>{token}</code></p>}
    </div>}
    {enrolled && !machine.granted && <div><p>{copy.allowHelp}</p>
      <button type="button" className="btn" disabled={busy} onClick={() => act(() => api.allow(machine.nodeId))}>{copy.allow}</button></div>}
    {enrolled && machine.granted && <>
      {machine.asked ? <p role="status">{copy.asking}</p>
        : <button type="button" className="btn btn-ghost" disabled={busy} onClick={() => act(() => api.refresh(machine.nodeId))}>{copy.refresh}</button>}
      {machine.listedAt && machine.recipes.length === 0 && <p>{copy.noRecipes}</p>}
      <ul className="maintenance-cards">
        {machine.approvals.map(item => <li key={item.id}>
          <h3>{item.title}</h3>
          <p>{copy.version(item.version)} · {copy.limit(item.maximumChanges)}</p>
          <p><strong>{item.stopped ? copy.stopped : copy.approved}</strong> {!item.current ? copy.changedFiles : item.stopped ? null
            : item.runAt && item.nextRunAt ? copy.daily(item.runAt, date(item.nextRunAt)) : copy.byHand}</p>
          <div className="maintenance-actions">
            {item.stopped ? <button type="button" className="btn" disabled={busy} onClick={() => act(() => api.start(item.id))}>{copy.start}</button>
              : <button type="button" className="btn" disabled={busy || !item.current} onClick={() => act(() => api.run(item.id))}>{copy.runNow}</button>}
            <button type="button" className="btn btn-ghost" disabled={busy} onClick={() => act(() => api.withdraw(item.id))}>{copy.withdraw}</button>
          </div>
        </li>)}
        {machine.recipes.filter(recipe => !machine.approvals.some(item => item.folder === recipe.folder && item.current)).map(recipe => <li key={recipe.folder}>
          <h3>{recipe.title}</h3>
          <p>{copy.version(recipe.version)} · {copy.limit(recipe.maximumChanges)}</p>
          {recipe.notes && <p>{recipe.notes}</p>}
          <p><strong>{recipe.allowed ? copy.waits : copy.notAllowed}</strong></p>
          {recipe.allowed && <button type="button" className="btn" disabled={busy}
            onClick={() => act(() => api.plan(machine.nodeId, recipe.folder))}>{copy.see}</button>}
        </li>)}
      </ul>
      <h3>{copy.records}</h3>
      {machine.runs.length === 0 ? <p>{copy.noRecords}</p> : <ul className="maintenance-runs">
        {machine.runs.map(run => <li key={run.id}>
          <span>{date(run.createdAt)}</span> <span>{title(machine, run)}</span> <strong>{copy.outcome(run)}</strong>
          {run.completedAt && run.changed + run.kept + run.failed > 0 && <button type="button" className="btn btn-ghost" disabled={busy}
            aria-label={`${copy.details}: ${title(machine, run)}, ${date(run.createdAt)}`} onClick={() => show(run)}>{copy.details}</button>}
        </li>)}
      </ul>}
      {open && <RunDetail key={open.run.id} {...open} copy={copy} busy={busy} heading={title(machine, open.run)} close={() => setOpen(undefined)}
        limit={machine.recipes.find(recipe => recipe.folder === open.run.folder)?.maximumChanges}
        approve={open.run.applies || open.run.outcome !== "Succeeded" ? undefined
          : runAt => act(async () => { await api.approve(open.run.id, runAt); setOpen(undefined); })} />}
    </>}
  </section>;
}

function title(machine: Machine, run: Run) {
  return machine.recipes.find(recipe => recipe.folder === run.folder)?.title ?? run.folder;
}

type DetailProps = { run: Run; items: RunItem[]; copy: MaintenanceMessages; busy: boolean; heading: string; limit?: number; close: () => void; approve?: (runAt: string | null) => Promise<void> };

function RunDetail({ run, items, copy, busy, heading, limit, close, approve }: DetailProps) {
  const [daily, setDaily] = useState(true);
  const [hour, setHour] = useState("03:00");
  const groups = [
    { heading: run.applies ? copy.changed(run.changed) : copy.wouldChange(run.changed), items: items.filter(item => item.result === "Change" || item.result === "Changed") },
    { heading: copy.failedItems(run.failed), items: items.filter(item => item.result === "Failed") },
    { heading: copy.kept(run.kept), items: items.filter(item => item.result === "Kept") },
  ].filter(group => group.items.length > 0);
  function submit(event: FormEvent) {
    event.preventDefault();
    void approve?.(daily ? hour : null);
  }

  return <section className="maintenance-detail" aria-label={heading}>
    <header><h3>{heading}</h3><button type="button" className="btn btn-ghost" onClick={close}>{copy.close}</button></header>
    {groups.map(group => <div key={group.heading}><h4>{group.heading}</h4>
      <ul>{group.items.map(item => <li key={item.name}><code>{item.name}</code> {item.reason}</li>)}</ul></div>)}
    {approve && <form onSubmit={submit}><h4>{copy.approveTitle}</h4><p>{copy.approveHelp}</p>
      {limit !== undefined && run.changed > limit && <p role="note">{copy.overLimit}</p>}
      <label><input type="checkbox" checked={daily} onChange={event => setDaily(event.target.checked)} /> {copy.everyDay}</label>
      {daily && <label>{copy.hour} <input type="time" required value={hour} onChange={event => setHour(event.target.value)} /></label>}
      <button type="submit" className="btn" disabled={busy}>{copy.approve}</button></form>}
  </section>;
}
