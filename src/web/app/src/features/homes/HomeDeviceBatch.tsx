import { useId, useState } from "react";
import { useTranslation } from "react-i18next";
import type { ApiError } from "../../api/request";
import { homesApi, type HomeConnection, type HomeEntity } from "../settings/homes/homesApi";
import { DeviceRoom } from "./DeviceRoom";

const maximumBatchSize = 256;

export function HomeDeviceBatch({ connection, familyId, showConnection, reload, onChanged }: {
  connection: HomeConnection;
  familyId: string;
  showConnection: boolean;
  reload: () => void;
  onChanged: () => void;
}) {
  const { t } = useTranslation("settings");
  const roomsId = useId();
  const kindsId = useId();
  const [selection, setSelection] = useState<string[]>([]);
  const [room, setRoom] = useState("");
  const [kind, setKind] = useState("");
  const [savedCount, setSavedCount] = useState(0);
  const [failure, setFailure] = useState<"changed" | "failed">();
  const [busy, setBusy] = useState(false);
  const [refreshRevision, setRefreshRevision] = useState<number>();
  const waiting = busy || refreshRevision === connection.revision;
  const eligible = connection.entities.filter(device => device.canEditClassificationInBatch ?? device.canBatchClassify);
  const eligibleIds = new Set(eligible.map(device => device.entityId));
  const selected = eligible.filter(device => selection.includes(device.entityId));
  const selectedIds = selected.map(device => device.entityId);
  const selectedSet = new Set(selectedIds);
  const targetRoom = room.trim();
  const roomOnly = selected.some(device => device.securityDevice);
  const targetKind = roomOnly ? "" : kind.trim();
  const ready = selected.length > 0 && Boolean(targetRoom || targetKind)
    && selected.every(device => (targetRoom || device.room) && (targetKind || device.kind));
  const rooms = new Map<string, HomeEntity[]>();
  const unassigned: HomeEntity[] = [];
  for (const device of connection.entities) {
    if (device.room) {
      const group = rooms.get(device.room) ?? [];
      group.push(device);
      rooms.set(device.room, group);
    } else {
      unassigned.push(device);
    }
  }
  const knownRooms = [...rooms.keys()].sort((first, second) => first.localeCompare(second));
  const knownKinds = [...new Set(connection.entities.flatMap(device => device.kind ? [device.kind] : []))].sort();

  function renderGroup(name: string, devices: HomeEntity[], key: string) {
    const toSelect = devices.filter(device => eligibleIds.has(device.entityId) && !selectedSet.has(device.entityId))
      .map(device => device.entityId);
    return <DeviceRoom key={key} name={name} count={devices.length}
      devices={devices.map(device => ({ ...device, key: device.entityId }))}
      selection={devices.some(device => eligibleIds.has(device.entityId)) ? {
        checked: device => selectedSet.has(device.entityId),
        disabled: device => waiting || !eligibleIds.has(device.entityId) ||
          (!selectedSet.has(device.entityId) && selectedIds.length >= maximumBatchSize),
        toggle: (device, checked) => {
          setSavedCount(0);
          setSelection(checked ? [...selectedIds, device.entityId] : selectedIds.filter(id => id !== device.entityId));
        },
        canSelectAll: !waiting && toSelect.length > 0 && selected.length + toSelect.length <= maximumBatchSize,
        selectAll: () => {
          setSavedCount(0);
          setSelection([...selectedIds, ...toSelect]);
        },
      } : undefined} />;
  }

  async function save() {
    if (!ready || waiting) return;
    setBusy(true);
    setSavedCount(0);
    setFailure(undefined);
    try {
      await homesApi.classifyBatch(familyId, connection.id, selectedIds,
        { room: targetRoom || undefined, kind: targetKind || undefined }, connection.revision);
      setSavedCount(selectedIds.length);
      setSelection([]);
      setRoom("");
      setKind("");
      setRefreshRevision(connection.revision);
      reload();
      onChanged();
    } catch (error) {
      if ((error as ApiError).status === 409) {
        setFailure("changed");
        setSelection([]);
        setRefreshRevision(connection.revision);
        reload();
      } else {
        setFailure("failed");
      }
    } finally {
      setBusy(false);
    }
  }

  return <section className="home-device-batch">
    {showConnection && <h3>{connection.name}</h3>}
    {!connection.entities.length ? <p>{t("homes.noLocatedDevices")}</p> : <div className="home-device-grid">
      {knownRooms.map(name => renderGroup(name, rooms.get(name)!, `room:${name}`))}
      {unassigned.length > 0 && renderGroup(t("homes.roomBatch.unassigned"), unassigned, "unassigned")}
    </div>}
    {selected.length > 0 && <form className="home-device-editor home-entity-form" onSubmit={event => {
      event.preventDefault();
      void save();
    }}>
      <div className="home-device-edit-summary">
        <strong role="status">{t("homes.roomBatch.selected", { count: selected.length })}</strong>
        <button type="button" className="c-button c-button--ghost" disabled={waiting}
          onClick={() => setSelection([])}>{t("homes.batch.clearSelection")}</button>
      </div>
      <div className="home-device-edit-fields">
        <label>{t("homes.roomBatch.room")}<input list={roomsId} disabled={waiting} maxLength={200} value={room}
          onChange={event => setRoom(event.target.value)} placeholder={t("homes.roomBatch.keep")} /></label>
        <datalist id={roomsId}>{knownRooms.map(name => <option key={name} value={name} />)}</datalist>
        <label>{t("homes.roomBatch.kind")}<input list={kindsId} disabled={waiting || roomOnly} maxLength={100}
          value={roomOnly ? "" : kind} onChange={event => setKind(event.target.value)}
          placeholder={t("homes.roomBatch.keep")} /></label>
        <datalist id={kindsId}>{knownKinds.map(name => <option key={name} value={name} />)}</datalist>
      </div>
      <div className="home-device-edit-submit">
        {roomOnly ? <span>{t("homes.roomBatch.securityRoomOnly")}</span>
          : !ready && <span>{t("homes.roomBatch.requiredFields")}</span>}
        <button type="submit" className="c-button" disabled={!ready || waiting}>
          {t("homes.roomBatch.save", { count: selected.length })}
        </button>
      </div>
    </form>}
    {eligible.length > maximumBatchSize && <p>{t("homes.batch.limit", { count: maximumBatchSize })}</p>}
    {failure && <p role="alert">{t(`homes.${failure}`)}</p>}
    {savedCount > 0 && <p className="home-device-saved" role="status">{t("homes.roomBatch.saved", { count: savedCount })}</p>}
  </section>;
}
