import { useEffect, useState, type FormEvent } from "react";
import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { type ApiError } from "../../../api/request";
import { AgentPortrait } from "../AgentPortrait";
import { agentPortraits } from "../agentPortraits";
import { personalAgentDraftMessages } from "./personalAgentDraftMessages";
import { personalAgentDraftsApi, type PersonalAgentDraft } from "./personalAgentDraftsApi";

type DraftList = Awaited<ReturnType<typeof personalAgentDraftsApi.list>>;
type Editor = { draft?: PersonalAgentDraft; name: string; purpose: string; portrait: string; agentType: string };

export function PersonalAgentDraftsPanel() {
  const { i18n } = useTranslation();
  const copy = personalAgentDraftMessages(i18n.resolvedLanguage);
  const [data, setData] = useState<DraftList>();
  const [loadFailed, setLoadFailed] = useState(false);
  const [error, setError] = useState<"save" | "changed">();
  const [edit, setEdit] = useState<Editor>();
  const [removing, setRemoving] = useState<PersonalAgentDraft>();
  const [acknowledged, setAcknowledged] = useState(false);
  const [working, setWorking] = useState(false);
  const [reload, setReload] = useState(0);
  const selectedType = data?.types?.find(type => type.id === edit?.agentType);

  useEffect(() => {
    const controller = new AbortController();
    void personalAgentDraftsApi.list(controller.signal).then(result => {
      if (!controller.signal.aborted) setData(result);
    }).catch(() => {
      if (!controller.signal.aborted) setLoadFailed(true);
    });
    return () => controller.abort();
  }, [reload]);

  function refresh() {
    setData(undefined);
    setLoadFailed(false);
    setError(undefined);
    setEdit(undefined);
    setRemoving(undefined);
    setAcknowledged(false);
    setReload(current => current + 1);
  }

  function editDraft(draft?: PersonalAgentDraft) {
    setError(undefined);
    setRemoving(undefined);
    setAcknowledged(false);
    const type = draft ? data?.types?.find(item => item.id === draft.agentType) : data?.types?.[0];
    setEdit({ draft, name: draft?.name ?? "", purpose: draft?.purpose ?? type?.instructions ?? "",
      portrait: draft?.portrait ?? "initial", agentType: type?.id ?? "" });
  }

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!edit || working || (!selectedType && (!edit.name.trim() || !edit.purpose.trim())) ||
      (data?.child && !acknowledged)) return;
    setWorking(true);
    setError(undefined);
    try {
      const input = {
        name: edit.name.trim(), purpose: edit.purpose.trim(),
        revision: edit.draft?.revision, acknowledgedChildDisclosure: acknowledged, portrait: edit.portrait,
        agentType: edit.agentType || undefined,
      };
      if (edit.draft) await personalAgentDraftsApi.change(edit.draft.id, input);
      else await personalAgentDraftsApi.create(input);
      refresh();
    } catch (failure) {
      setError((failure as ApiError).status === 409 ? "changed" : "save");
    } finally { setWorking(false); }
  }

  async function remove() {
    if (!removing || working) return;
    setWorking(true);
    setError(undefined);
    try {
      await personalAgentDraftsApi.remove(removing.id, removing.revision);
      refresh();
    } catch (failure) {
      setError((failure as ApiError).status === 409 ? "changed" : "save");
    } finally { setWorking(false); }
  }

  return <section className="agent-detail personal-agent-drafts" aria-label={copy.title}>
    <h2>{copy.title}</h2>
    <p>{copy.draftScope}</p>
    {loadFailed ? <div role="alert">{copy.loadFailed} <button type="button" onClick={refresh}>{copy.retry}</button></div>
      : !data ? <p role="status">{copy.loading}</p> : <>
        {data.child && <p>{copy.childNotice}</p>}
        {data.drafts.map(draft => <article key={draft.id} className="personal-agent-draft">
          <div className="personal-agent-portrait-row">
            <AgentPortrait name={draft.name} portrait={draft.portrait} />
            <h3>{draft.name}</h3>
          </div>
          <p>{draft.confirmed ? copy.confirmed : copy.draft}{draft.ownerName && ` · ${draft.ownerName}`}</p>
          {draft.agentType && <p>{data.types?.find(type => type.id === draft.agentType)?.name}</p>}
          <p>{draft.purpose}</p>
          <Link to={`/chats/personal/${draft.id}`}>{copy.openChat}</Link>
          {draft.canEdit && <>
            <button type="button" disabled={working} onClick={() => editDraft(draft)}>{copy.edit}</button>
            <button type="button" disabled={working} onClick={() => {
              setEdit(undefined); setError(undefined); setRemoving(draft);
            }}>{copy.remove}</button>
            {removing?.id === draft.id && <>
              <button type="button" disabled={working} onClick={() => { void remove(); }}>{copy.confirmRemove}</button>
              <button type="button" disabled={working} onClick={() => setRemoving(undefined)}>{copy.cancel}</button>
            </>}
          </>}
        </article>)}
        {!edit && !removing && <button className="c-button" type="button" onClick={() => editDraft()}>{copy.create}</button>}
        {edit && <form className="agent-skill-form" onSubmit={event => { void save(event); }}>
          {data.child && <label>
            <input type="checkbox" checked={acknowledged} onChange={event => setAcknowledged(event.target.checked)} />
            {copy.acknowledge}
          </label>}
          <fieldset disabled={working || (data.child && !acknowledged)}>
            {!!data.types?.length && <label>{copy.agentType}
              <select value={edit.agentType} onChange={event => {
                const type = data.types?.find(item => item.id === event.target.value);
                setEdit({ ...edit, agentType: event.target.value,
                  purpose: !edit.purpose.trim() || edit.purpose === selectedType?.instructions
                    ? type?.instructions ?? "" : edit.purpose });
              }}>
                {!edit.agentType && <option value="">{copy.currentType}</option>}
                {data.types.map(type => <option key={type.id} value={type.id}>{type.name}</option>)}
              </select>
            </label>}
            {selectedType && <p>{selectedType.tools.includes("read_agenda") ? copy.agendaTool : copy.noTools}</p>}
            <label>{copy.name}
              <input required={!selectedType} maxLength={80} placeholder={selectedType?.name} value={edit.name}
                onChange={event => setEdit({ ...edit, name: event.target.value })} />
            </label>
            <label>{copy.purpose}
              <textarea required={!selectedType} maxLength={1000} rows={4} value={edit.purpose}
                onChange={event => setEdit({ ...edit, purpose: event.target.value })} />
            </label>
            <div className="personal-agent-portrait-row">
              <AgentPortrait name={edit.name || selectedType?.name || ""} portrait={edit.portrait} />
              <label>{copy.portrait}
                <select value={edit.portrait} onChange={event => setEdit({ ...edit, portrait: event.target.value })}>
                  <option value="initial">{copy.portraits.initial}</option>
                  {Object.keys(agentPortraits).map(portrait => <option key={portrait} value={portrait}>
                    {copy.portraits[portrait as keyof typeof copy.portraits]}
                  </option>)}
                </select>
              </label>
            </div>
            <button className="c-button" type="submit">{copy.save}</button>
          </fieldset>
          <button type="button" disabled={working} onClick={() => { setEdit(undefined); setError(undefined); }}>{copy.cancel}</button>
        </form>}
        {error && <div role="alert">
          {error === "changed" ? copy.changed : copy.saveFailed}
          {error === "changed" && <button type="button" onClick={refresh}>{copy.retry}</button>}
        </div>}
      </>}
  </section>;
}
