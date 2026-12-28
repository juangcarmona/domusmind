import { useState } from "react";
import { useTranslation } from "react-i18next";
import { telegramApi } from "./telegramApi";
import type { IssuedChallenge, Run, Snapshot } from "./types";

export function TelegramIdentity({ data, run }: { data: Snapshot; run: Run }) {
  const { t } = useTranslation("telegram"); const status = data.integration;
  const [issued, setIssued] = useState<IssuedChallenge>(); const [confirmed, setConfirmed] = useState(false);
  const own = status.bindings.find(x => x.isOwn); const challenge = status.ownChallenge;
  return <section aria-labelledby="telegram-identity-title">
    <h3 id="telegram-identity-title">{t("identityTitle")}</h3><p>{t("identityHelp")}</p>
    {own ? <>
      <p>{t("ownIdentity", { id: own.telegramUserId })}</p>
      <button className="btn btn-secondary" type="button" onClick={() => { if (window.confirm(t("revokeIdentityConfirm"))) void run(() => telegramApi.revokeIdentity(data.familyId)); }}>{t("revokeIdentity")}</button>
    </> : <>
      <button className="btn btn-primary" type="button" disabled={!status.pairing} onClick={async () => { const result = await run(() => telegramApi.challenge(data.familyId)); if (result) { setIssued(result); setConfirmed(false); } }}>{t(challenge ? "newChallenge" : "beginIdentity")}</button>
      {issued && issued.challengeId === challenge?.id && <>
        <p>{t("postInstruction")}</p>
        <label className="settings-field"><span>{t("linkCommand")}</span><textarea readOnly rows={3} value={issued.instruction} onFocus={e => e.currentTarget.select()} autoComplete="off" /></label>
        <p>{t("expires", { date: new Date(issued.expiresAtUtc).toLocaleString() })}</p>
      </>}
      {challenge && !issued && !challenge.observedTelegramUserId && <p>{t("challengeReload")}</p>}
      {challenge?.observedTelegramUserId && <>
        <p>{t("observedIdentity", { id: challenge.observedTelegramUserId })}</p>
        <label className="telegram-check"><input type="checkbox" checked={confirmed} onChange={e => setConfirmed(e.target.checked)} />{t("confirmOwnIdentity")}</label>
        <button className="btn btn-primary" type="button" disabled={!confirmed} onClick={async () => { const result = await run(() => telegramApi.confirm(data.familyId, challenge.id)); if (result) { setIssued(undefined); setConfirmed(false); } }}>{t("confirmIdentity")}</button>
      </>}
    </>}
  </section>;
}
