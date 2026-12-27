import { useState } from "react";
import { useTranslation } from "react-i18next";
import { homesApi, type HomeAreaPreview } from "./homesApi";

type Props = {
  familyId: string;
  homeId: string;
  revision: number;
  eligible: ReadonlySet<string>;
  maximumBatchSize: number;
  busy: boolean;
  change: (operation: () => Promise<void>) => Promise<void>;
  onChoose: (room: string, ids: string[]) => void;
};

export function HomeAreaSuggestions({ familyId, homeId, revision, eligible, maximumBatchSize, busy, change, onChoose }: Props) {
  const { t } = useTranslation("settings");
  const [preview, setPreview] = useState<HomeAreaPreview>();
  const [fetching, setFetching] = useState(false);
  const [failed, setFailed] = useState(false);
  const [confirming, setConfirming] = useState(false);
  const current = preview?.revision === revision ? preview : undefined;
  const assignments = current?.assignments ?? [];
  const rooms = groupByRoom(assignments.filter(({ entityId }) => eligible.has(entityId)));
  const savable = assignments.filter(({ canSaveRoom }) => canSaveRoom);
  const saveRooms = groupByRoom(savable);

  async function load() {
    setFailed(false);
    setConfirming(false);
    setPreview(undefined);
    setFetching(true);
    try {
      setPreview(await homesApi.previewAreas(familyId, homeId, revision));
    } catch {
      setFailed(true);
    } finally {
      setFetching(false);
    }
  }

  function save() {
    if (busy || !current?.fingerprint || !savable.length) return;
    const { fingerprint } = current;
    setConfirming(false);
    setPreview(undefined);
    void change(() => homesApi.saveSuggestedRooms(familyId, homeId, revision, fingerprint));
  }

  return <section className="home-area-suggestions" aria-label={t("homes.batch.areaSource")}>
    <button type="button" className="c-button c-button--ghost" disabled={busy || fetching} onClick={() => void load()}>
      {t(fetching ? "homes.batch.loadingAreas" : "homes.batch.loadAreas")}
    </button>
    {(failed || current?.available === false) && <p role="status">{t("homes.batch.areasUnavailable")}</p>}
    {!!current?.fingerprint && saveRooms.size > 0 && <div>
      {confirming ? <>
        <p>{t("homes.batch.confirmRoomSave", { count: savable.length })}</p>
        <ul aria-label={t("homes.batch.roomSaveRooms")}>
          {[...saveRooms].sort(([left], [right]) => left.localeCompare(right)).map(([area, entries]) =>
            <li key={area}><details>
              <summary>{t("homes.batch.roomSaveSummary", { area, count: entries.length })}</summary>
              <ul className="home-room-save-entities">{entries.map(entry => <AreaEntity key={entry.entityId} entry={entry} />)}</ul>
            </details></li>)}
        </ul>
        <div className="homes-actions">
          <button type="button" className="c-button" disabled={busy} onClick={save}>{t("homes.batch.applyRooms")}</button>
          <button type="button" className="c-button c-button--ghost" disabled={busy} onClick={() => setConfirming(false)}>{t("homes.cancel")}</button>
        </div>
      </> : <button type="button" className="c-button" disabled={busy} onClick={() => setConfirming(true)}>
        {t("homes.batch.saveSuggestedRooms")}
      </button>}
    </div>}
    {current?.available && (rooms.size ? <ul>
      {[...rooms].sort(([left], [right]) => left.localeCompare(right)).map(([area, entries]) => <li key={area}>
        <button type="button" className="c-button c-button--ghost" disabled={busy || entries.length > maximumBatchSize}
          onClick={() => onChoose(area, entries.map(entry => entry.entityId))}>{t("homes.batch.useArea", { area, count: entries.length })}</button>
        {!confirming && entries.some(entry => entry.display) && <details>
          <summary>{t("homes.batch.showRegistryNames")}</summary>
          <ul className="home-room-save-entities">{entries.map(entry => <AreaEntity key={entry.entityId} entry={entry} />)}</ul>
        </details>}
      </li>)}
    </ul> : <p role="status">{t("homes.batch.noAreaSuggestions")}</p>)}
  </section>;
}

type AreaAssignment = HomeAreaPreview["assignments"][number];

function AreaEntity({ entry }: { entry: AreaAssignment }) {
  const { t } = useTranslation("settings");
  const names = [entry.display?.deviceName, entry.display?.entityName].filter((value): value is string => !!value);
  return <li>
    {names.length > 0 && <span title={t("homes.batch.registryNameSource")}>{[...new Set(names)].join(" · ")} </span>}
    <code>{entry.entityId}</code>
  </li>;
}

function groupByRoom(assignments: AreaAssignment[]): Map<string, AreaAssignment[]> {
  const rooms = new Map<string, AreaAssignment[]>();
  for (const assignment of assignments) {
    const entries = rooms.get(assignment.area);
    if (entries) entries.push(assignment);
    else rooms.set(assignment.area, [assignment]);
  }
  return rooms;
}
