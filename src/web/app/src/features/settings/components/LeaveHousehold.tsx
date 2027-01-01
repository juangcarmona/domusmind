import { useState } from "react";
import { useTranslation } from "react-i18next";
import { request } from "../../../api/request";
import { useAuth } from "../../../auth/AuthProvider";
import { useAppSelector } from "../../../store/hooks";

export function DeparturePrompt({ step, busy, confirm, cancel }: {
  step: number;
  busy: boolean;
  confirm: () => void;
  cancel: () => void;
}) {
  const { t } = useTranslation("settings");
  return <div role="group" aria-labelledby="departure-step" aria-live="polite">
    <h3 id="departure-step">{t("departure.step", { step })}</h3>
    <p>{t("departure.consequences")}</p>
    <button className="btn" type="button" disabled={busy} onClick={cancel}>{t("departure.cancel")}</button>
    <button className="btn" type="button" disabled={busy} onClick={confirm}>
      {t(step === 3 ? "departure.leave" : "departure.confirm")}
    </button>
  </div>;
}

export function LeaveHousehold() {
  const { t } = useTranslation("settings");
  const { logout } = useAuth();
  const me = useAppSelector(state => state.household.members.find(member => member.isCurrentUser));
  const [prompt, setPrompt] = useState<{ token: string; step: number }>();
  const [busy, setBusy] = useState(false);
  const [failed, setFailed] = useState(false);
  if (!me) return null;
  const path = `/api/families/${me.familyId}/leave`;

  async function advance() {
    setBusy(true);
    setFailed(false);
    try {
      const token = await request<string>(path, prompt
        ? { method: "PUT", body: JSON.stringify(prompt) }
        : { method: "POST" });
      if (prompt?.step === 3) {
        await logout();
      } else {
        setPrompt({ token, step: (prompt?.step ?? 0) + 1 });
      }
    } catch {
      setPrompt(undefined);
      setFailed(true);
    } finally {
      setBusy(false);
    }
  }

  async function cancel() {
    setBusy(true);
    try {
      await request<void>(path, { method: "DELETE" });
      setPrompt(undefined);
      setFailed(false);
    } catch {
      setFailed(true);
    } finally {
      setBusy(false);
    }
  }

  return <div className="settings-subsection">
    {me.isManager ? <p>{t("departure.resign")}</p> : prompt
      ? <DeparturePrompt step={prompt.step} busy={busy} confirm={advance} cancel={cancel} />
      : <button className="btn" type="button" disabled={busy} onClick={advance}>{t("departure.start")}</button>}
    {failed && <p role="alert" className="error-msg">{t("departure.failed")}</p>}
  </div>;
}
