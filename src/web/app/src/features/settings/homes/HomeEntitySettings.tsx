import { useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { homesApi, type HomeEntity } from "./homesApi";

type Props = {
  familyId: string;
  homeId: string;
  entity: HomeEntity;
  revision: number;
  opened: boolean;
  busy: boolean;
  proposal?: { room?: string; kind?: string };
  change: (operation: () => Promise<void>) => Promise<void>;
};

export function HomeEntitySettings({ familyId, homeId, entity, revision, opened, busy, change, proposal }: Props) {
  const { t } = useTranslation("settings");
  const [room, setRoom] = useState(entity.room || (!entity.classified ? proposal?.room : undefined) || "");
  const [kind, setKind] = useState(entity.kind || (!entity.classified ? proposal?.kind : undefined) || "");
  const [securityDevice, setSecurityDevice] = useState(entity.securityDevice);
  const [confirmRestriction, setConfirmRestriction] = useState(false);

  function classify(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy || !room.trim() || !kind.trim()) return;
    void change(() => homesApi.classify(familyId, homeId, entity.entityId,
      { room: room.trim(), kind: kind.trim(), securityDevice }, revision));
  }

  return <details className="home-entity" open={proposal ? true : undefined}>
    <summary>
      <strong>{entity.entityId}</strong>
      {!entity.classified && entity.room && <span>{entity.room}</span>}
      <span>{t(entity.restricted ? "homes.restricted" : !entity.classified ? "homes.unclassified"
        : entity.snapshot ? "homes.snapshot" : entity.snapshotWhenOpened ? "homes.snapshotWhenOpened"
        : entity.readable && opened ? "homes.readable" : entity.readableWhenOpened ? "homes.readableWhenOpened" : "homes.unavailable")}</span>
    </summary>
    {entity.reason && <p className="home-entity-reason">{t(`homes.reasons.${entity.reason}`, { defaultValue: entity.reason })}</p>}
    {!!entity.actions?.length && <ul className="home-capabilities" aria-label={t("homes.deviceActions")}>
      {entity.actions.map(action => <li key={action.verb}>
        <strong>{t(`homes.verbs.${action.verb}`, { defaultValue: action.verb })}</strong>{" · "}
        {action.reason ? t(`homes.reasons.${action.reason}`, { defaultValue: action.reason })
          : t(entity.securityDevice ? "homes.adultChats" : "homes.requiresConfirmation")}
      </li>)}
    </ul>}
    <form className="home-entity-form" onSubmit={classify}>
      <label>{t("homes.room")}<input value={room} maxLength={200} required onChange={event => setRoom(event.target.value)} /></label>
      <label>{t("homes.kind")}<input value={kind} maxLength={100} required onChange={event => setKind(event.target.value)} /></label>
      <label className="home-checkbox">
        <input type="checkbox" checked={securityDevice} onChange={event => setSecurityDevice(event.target.checked)} />
        {t("homes.securityDevice")}
      </label>
      <div className="homes-actions">
        <button className="c-button" type="submit" disabled={busy || !room.trim() || !kind.trim()}>
          {t("homes.saveClassification")}
        </button>
        {confirmRestriction ? <>
          <button type="button" className="c-button c-button--ghost" disabled={busy} onClick={() => {
            setConfirmRestriction(false);
            void change(() => homesApi.restrict(familyId, homeId, entity.entityId, !entity.restricted, revision));
          }}>{t(entity.restricted ? "homes.confirmAllow" : "homes.confirmRestrict")}</button>
          <button type="button" className="c-button c-button--ghost" disabled={busy} onClick={() => setConfirmRestriction(false)}>
            {t("homes.cancel")}
          </button>
        </> : <button type="button" className="c-button c-button--ghost" disabled={busy} onClick={() => setConfirmRestriction(true)}>
          {t(entity.restricted ? "homes.allow" : "homes.restrict")}
        </button>}
      </div>
    </form>
  </details>;
}
