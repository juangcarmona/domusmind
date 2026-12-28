import { useId, useState } from "react";
import { useTranslation } from "react-i18next";
import { HomeBatchClassification } from "./HomeBatchClassification";
import { HomeEntitySettings } from "./HomeEntitySettings";
import { isTechnicalEntity, matchesQuery, suggestedKind } from "./homeEntityPresentation";
import type { HomeConnection, HomeEntity } from "./homesApi";

type Props = {
  familyId: string;
  home: HomeConnection;
  busy: boolean;
  change: (operation: () => Promise<void>) => Promise<void>;
};

const unique = (values: string[]) => [...new Set(values)].sort((first, second) => first.localeCompare(second));

export function HomeEntityList({ familyId, home, busy, change }: Props) {
  const { t } = useTranslation("settings");
  const roomListId = useId();
  const kindListId = useId();
  const [query, setQuery] = useState("");
  const searching = query.trim().length > 0;
  const matches = searching ? home.entities.filter(entity => matchesQuery(entity, query)) : [];

  const rooms = new Map<string, HomeEntity[]>();
  for (const entity of home.entities) if (entity.room) rooms.set(entity.room, [...rooms.get(entity.room) ?? [], entity]);
  const sortedRooms = [...rooms].sort(([first], [second]) => first.localeCompare(second));
  const pending = home.entities.filter(entity => !entity.room && !entity.restricted);
  const unassigned = pending.filter(entity => !isTechnicalEntity(entity.entityId));
  const technical = pending.filter(entity => isTechnicalEntity(entity.entityId));
  const excluded = home.entities.filter(entity => !entity.room && entity.restricted);
  const knownRooms = unique(home.entities.flatMap(entity => entity.room ? [entity.room] : []));
  const knownKinds = unique(home.entities.flatMap(entity => [entity.kind || suggestedKind(entity.entityId)]));

  const renderEntity = (entity: HomeEntity) => (
    <HomeEntitySettings key={`${entity.entityId}:${home.revision}`} familyId={familyId} homeId={home.id}
      entity={entity} revision={home.revision} opened={home.openedToFamily} busy={busy} change={change}
      roomListId={roomListId} kindListId={kindListId} />
  );

  return <section className="home-entities" aria-label={t("homes.entities")}>
    <h4>{t("homes.entities")}</h4>
    <datalist id={roomListId}>{knownRooms.map(name => <option key={name} value={name} />)}</datalist>
    <datalist id={kindListId}>{knownKinds.map(name => <option key={name} value={name} />)}</datalist>
    <HomeBatchClassification familyId={familyId} home={home} busy={busy} change={change} />
    <label className="home-entity-search">{t("homes.search")}
      <input type="search" value={query} onChange={event => setQuery(event.target.value)} />
    </label>
    {searching && <section aria-label={t("homes.searchResults")}>
      {matches.length ? matches.map(renderEntity) : <p role="status">{t("homes.searchEmpty")}</p>}
    </section>}
    <div hidden={searching}>
    {sortedRooms.length > 0 ? sortedRooms.map(([room, entities]) => <section key={room} className="home-device-room">
      <h5>{room}</h5>
      {entities.map(renderEntity)}
    </section>) : <p>{t("homes.noLocatedDevices")}</p>}
    {unassigned.length > 0 && <details className="home-unassigned">
      <summary>{t("homes.connectionInventory", { count: unassigned.length })}</summary>
      <p>{t("homes.connectionInventoryDescription")}</p>
      {unassigned.map(renderEntity)}
    </details>}
    {technical.length > 0 && <details className="home-unassigned">
      <summary>{t("homes.technicalInventory", { count: technical.length })}</summary>
      <p>{t("homes.technicalInventoryDescription")}</p>
      {technical.map(renderEntity)}
    </details>}
    {excluded.length > 0 && <details className="home-unassigned">
      <summary>{t("homes.excludedConnectionInventory", { count: excluded.length })}</summary>
      {excluded.map(renderEntity)}
    </details>}
    </div>
  </section>;
}
