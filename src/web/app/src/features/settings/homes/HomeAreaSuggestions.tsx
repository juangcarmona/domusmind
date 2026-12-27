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
  onChoose: (room: string, ids: string[]) => void;
};

export function HomeAreaSuggestions({ familyId, homeId, revision, eligible, maximumBatchSize, busy, onChoose }: Props) {
  const { t } = useTranslation("settings");
  const [preview, setPreview] = useState<HomeAreaPreview>();
  const [fetching, setFetching] = useState(false);
  const [failed, setFailed] = useState(false);
  const current = preview?.revision === revision ? preview : undefined;
  const rooms = new Map<string, string[]>();

  for (const { entityId, area } of current?.assignments ?? []) {
    if (!eligible.has(entityId)) continue;
    const ids = rooms.get(area);
    if (ids) ids.push(entityId);
    else rooms.set(area, [entityId]);
  }

  async function load() {
    setFailed(false);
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

  return <section className="home-area-suggestions" aria-label={t("homes.batch.areaSource")}>
    <button type="button" className="c-button c-button--ghost" disabled={busy || fetching} onClick={() => void load()}>
      {t(fetching ? "homes.batch.loadingAreas" : "homes.batch.loadAreas")}
    </button>
    {(failed || current?.available === false) && <p role="status">{t("homes.batch.areasUnavailable")}</p>}
    {current?.available && (rooms.size ? <ul>
      {[...rooms].sort(([left], [right]) => left.localeCompare(right)).map(([area, ids]) => <li key={area}>
        <button type="button" className="c-button c-button--ghost" disabled={busy || ids.length > maximumBatchSize}
          onClick={() => onChoose(area, ids)}>{t("homes.batch.useArea", { area, count: ids.length })}</button>
      </li>)}
    </ul> : <p role="status">{t("homes.batch.noAreaSuggestions")}</p>)}
  </section>;
}
