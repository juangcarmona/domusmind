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
          {[...saveRooms].sort(([left], [right]) => left.localeCompare(right)).map(([area, ids]) =>
            <li key={area}><details>
              <summary>{t("homes.batch.roomSaveSummary", { area, count: ids.length })}</summary>
              <ul className="home-room-save-entities">{ids.map(id => <li key={id}>{id}</li>)}</ul>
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
      {[...rooms].sort(([left], [right]) => left.localeCompare(right)).map(([area, ids]) => <li key={area}>
        <button type="button" className="c-button c-button--ghost" disabled={busy || ids.length > maximumBatchSize}
          onClick={() => onChoose(area, ids)}>{t("homes.batch.useArea", { area, count: ids.length })}</button>
      </li>)}
    </ul> : <p role="status">{t("homes.batch.noAreaSuggestions")}</p>)}
  </section>;
}

function groupByRoom(assignments: HomeAreaPreview["assignments"]): Map<string, string[]> {
  const rooms = new Map<string, string[]>();
  for (const { entityId, area } of assignments) {
    const ids = rooms.get(area);
    if (ids) ids.push(entityId);
    else rooms.set(area, [entityId]);
  }
  return rooms;
}
