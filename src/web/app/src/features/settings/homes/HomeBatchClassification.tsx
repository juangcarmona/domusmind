import { useId, useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { HomeAreaSuggestions } from "./HomeAreaSuggestions";
import { homesApi, type HomeConnection } from "./homesApi";

const maximumBatchSize = 256;

type Props = {
  familyId: string;
  home: HomeConnection;
  busy: boolean;
  change: (operation: () => Promise<void>) => Promise<void>;
};

export function HomeBatchClassification({ familyId, home, busy, change }: Props) {
  const { t } = useTranslation("settings");
  const roomsId = useId();
  const [query, setQuery] = useState("");
  const [selection, setSelection] = useState<string[]>([]);
  const [room, setRoom] = useState("");
  const [kind, setKind] = useState("");
  const eligible = home.entities.filter(entity => entity.canBatchClassify);
  const knownRooms = [...new Set(home.entities.flatMap(entity => entity.room ? [entity.room] : []))].sort();
  const filtered = eligible.filter(entity => entity.entityId.toLowerCase().includes(query.trim().toLowerCase()));
  const selectedBeforeRefresh = new Set(selection);
  const selectedIds = eligible.filter(entity => selectedBeforeRefresh.has(entity.entityId)).map(entity => entity.entityId);
  const selected = new Set(selectedIds);
  const missingFromSelection = filtered.filter(entity => !selected.has(entity.entityId));

  if (!eligible.length) return null;

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy || !room.trim() || !kind.trim() || !selectedIds.length) return;
    void change(async () => {
      await homesApi.classifyBatch(familyId, home.id, selectedIds, { room: room.trim(), kind: kind.trim() }, home.revision);
      setSelection([]);
    });
  }

  return <details className="home-entity">
    <summary>{t("homes.batch.title")}</summary>
    <form className="home-entity-form" onSubmit={submit}>
      <HomeAreaSuggestions familyId={familyId} homeId={home.id} revision={home.revision}
        change={change} eligible={new Set(eligible.map(entity => entity.entityId))} maximumBatchSize={maximumBatchSize} busy={busy}
        onChoose={(area, ids) => {
          setSelection(ids);
          setRoom(area);
          setQuery("");
        }} />
      <label>{t("homes.batch.filter")}<input type="search" value={query} onChange={event => setQuery(event.target.value)} /></label>
      <div className="homes-actions">
        <button type="button" className="c-button c-button--ghost"
          disabled={busy || !missingFromSelection.length || selectedIds.length + missingFromSelection.length > maximumBatchSize}
          onClick={() => setSelection([...selectedIds, ...missingFromSelection.map(entity => entity.entityId)])}>
          {t("homes.batch.selectMatches")}
        </button>
        <button type="button" className="c-button c-button--ghost" disabled={busy || !selectedIds.length}
          onClick={() => setSelection([])}>{t("homes.batch.clearSelection")}</button>
      </div>
      {selectedIds.length + missingFromSelection.length > maximumBatchSize && <p>{t("homes.batch.limit", { count: maximumBatchSize })}</p>}
      {filtered.length ? <fieldset className="home-batch-entities">
        <legend>{t("homes.batch.matchCount", { count: filtered.length })}</legend>
        {filtered.map(({ entityId }) => <label key={entityId} className="home-checkbox">
          <input type="checkbox" checked={selected.has(entityId)} disabled={busy || (!selected.has(entityId) && selectedIds.length >= maximumBatchSize)}
            onChange={event => setSelection(event.target.checked ? [...selectedIds, entityId] : selectedIds.filter(id => id !== entityId))} />
          <span>{entityId}</span>
        </label>)}
      </fieldset> : <p>{t("homes.batch.noMatches")}</p>}
      <label>{t("homes.room")}<input required maxLength={200} list={roomsId} value={room}
        onChange={event => setRoom(event.target.value)} /></label>
      <datalist id={roomsId}>{knownRooms.map(name => <option key={name} value={name} />)}</datalist>
      <label>{t("homes.kind")}<input required maxLength={100} value={kind} onChange={event => setKind(event.target.value)} /></label>
      <div className="homes-actions">
        <button type="submit" className="c-button" disabled={busy || !room.trim() || !kind.trim() || !selectedIds.length}>
          {t("homes.batch.save", { count: selectedIds.length })}
        </button>
      </div>
    </form>
  </details>;
}
