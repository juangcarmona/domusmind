import { useState } from "react";
import { useTranslation } from "react-i18next";
import { triggerOperationsApi, type TriggerGrants } from "./triggerOperationsApi";

const grants = ["source", "execution", "publication"] as const;

export function TriggerPermissions({ id, current, onChanged }: { id: string; current: TriggerGrants; onChanged: () => void }) {
  const { t } = useTranslation("agents");
  const [selected, setSelected] = useState<keyof TriggerGrants>();
  const [busy, setBusy] = useState(false);
  const [failed, setFailed] = useState(false);

  async function change(grant: keyof TriggerGrants) {
    if (busy) return;
    setBusy(true);
    setFailed(false);
    try {
      await triggerOperationsApi.setGrant(id, grant, !current[grant]);
      setSelected(undefined);
      onChanged();
    } catch { setFailed(true); }
    finally { setBusy(false); }
  }

  return <details className="automation-permissions">
    <summary>{t("triggerEditor.permissions")}</summary>
    <ul className="automation-runs">
      {grants.map(grant => <li key={grant}>
        <strong>{t(`triggerEditor.grants.${grant}`)}</strong>{" · "}
        {t(current[grant] ? "triggerEditor.allowed" : "triggerEditor.denied")}
        {selected === grant ? <div className="automation-actions">
          <button type="button" className="c-button" disabled={busy} onClick={() => { void change(grant); }}>
            {t(current[grant] ? "triggerEditor.confirmRevoke" : "triggerEditor.confirmAllow")}
          </button>
          <button type="button" className="c-button c-button--ghost" disabled={busy} onClick={() => setSelected(undefined)}>{t("dismiss")}</button>
        </div> : <button type="button" className="c-button c-button--ghost" disabled={busy} onClick={() => setSelected(grant)}>
          {t(current[grant] ? "triggerEditor.revoke" : "triggerEditor.allow")}
        </button>}
      </li>)}
    </ul>
    {failed && <p role="alert">{t("automationFailed")}</p>}
  </details>;
}
