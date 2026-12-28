import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { homesApi, type HomeConnection, type HomeDirectoryEntry } from "../settings/homes/homesApi";
import { HomeDeviceBatch } from "./HomeDeviceBatch";
import { DeviceRoom } from "./DeviceRoom";
import "./home-devices.css";

export function HomeDevices({ home, familyId, canManage, onChanged }: {
  home: HomeDirectoryEntry;
  familyId: string;
  canManage: boolean;
  onChanged: () => void;
}) {
  const { t } = useTranslation("settings");
  const [inventory, setInventory] = useState<{ connections?: HomeConnection[]; failed?: boolean }>({});
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    if (!canManage) return;
    const controller = new AbortController();
    void homesApi.list(familyId, controller.signal).then(result => {
      if (!controller.signal.aborted) {
        setInventory({ connections: result.homes.filter(connection => connection.homeId === home.id) });
      }
    }).catch(() => {
      if (!controller.signal.aborted) setInventory({ failed: true });
    });
    return () => controller.abort();
  }, [canManage, familyId, home.id, attempt]);

  const reload = () => setAttempt(value => value + 1);
  const connections = inventory.connections;
  return <section className="home-devices" aria-labelledby="home-rooms-title">
    <h2 id="home-rooms-title">{t("homes.directory.rooms")}</h2>
    {canManage ? inventory.failed ? <p role="alert">{t("homes.loadFailed")}{" "}
      <button type="button" className="c-button c-button--ghost" onClick={reload}>{t("homes.retry")}</button>
    </p> : connections ? connections.length ? connections.map(connection =>
      <HomeDeviceBatch key={connection.id} connection={connection} familyId={familyId}
        showConnection={connections.length > 1} reload={reload} onChanged={onChanged} />)
      : <p>{t("homes.noLocatedDevices")}</p> : <p role="status">{t("homes.loading")}</p>
      : home.rooms.length ? <div className="home-device-grid">
        {home.rooms.map(room => <DeviceRoom key={room.name} name={room.name} count={room.deviceCount}
          devices={room.devices?.map(device => ({ ...device, key: `${device.connectionId}:${device.entityId}` })) ?? []} />)}
      </div> : <p>{t("homes.noLocatedDevices")}</p>}
  </section>;
}
