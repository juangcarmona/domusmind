import { useTranslation } from "react-i18next";

type RoomDevice = { key: string; entityId: string; kind: string | null };
type DeviceSelection = {
  checked: (device: RoomDevice) => boolean;
  disabled: (device: RoomDevice) => boolean;
  toggle: (device: RoomDevice, checked: boolean) => void;
  selectAll: () => void;
  canSelectAll: boolean;
};

export function DeviceRoom({ name, count, devices, selection }: {
  name: string;
  count: number;
  devices: RoomDevice[];
  selection?: DeviceSelection;
}) {
  const { t } = useTranslation("settings");
  const rendered = devices.map(device => {
    const identity = <code>{device.entityId}</code>;
    return <li key={device.key}>
      {selection ? <label>
        <input type="checkbox" checked={selection.checked(device)} disabled={selection.disabled(device)}
          onChange={event => selection.toggle(device, event.target.checked)} />
        {identity}
      </label> : identity}
      <span>{device.kind ?? t("homes.unclassified")}</span>
    </li>;
  });

  if (!devices.length) return <p className="home-device-room-count">{name} · {t("homes.directory.devices", { count })}</p>;
  return <details className="home-device-group">
    <summary>{name}{" "}<span>{t("homes.directory.devices", { count })}</span></summary>
    {selection && <button className="c-button c-button--ghost home-device-select-room" type="button"
      disabled={!selection.canSelectAll} onClick={selection.selectAll}>{t("homes.roomBatch.selectRoom", { room: name })}</button>}
    <ul className="home-device-rows">{rendered}</ul>
  </details>;
}
