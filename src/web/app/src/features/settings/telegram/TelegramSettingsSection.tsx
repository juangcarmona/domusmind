import { useTranslation } from "react-i18next";
import { useAppSelector } from "../../../store/hooks";
import { TelegramAssistance } from "./TelegramAssistance";
import { TelegramDailySummary } from "./TelegramDailySummary";
import { TelegramDocumentAnswers } from "./TelegramDocumentAnswers";
import { TelegramGroup } from "./TelegramGroup";
import { TelegramSetup } from "./TelegramSetup";
import { TelegramUsageHelp } from "./TelegramUsageHelp";
import type { Run, Snapshot } from "./types";
import { useTelegramSettings } from "./useTelegramSettings";
import "./telegram.css";

function HouseholdTelegram({ familyId }: { familyId: string }) {
  const { t } = useTranslation("telegram");
  const { data, busy, error, success, refresh, run } = useTelegramSettings(familyId);
  return (
    <section className="settings-section telegram-settings" aria-labelledby="telegram-title" aria-busy={busy}>
      <h2 id="telegram-title" className="settings-section-title">Telegram</h2>
      <p>{t("intro")}</p>
      {error && (
        <div className="telegram-actions">
          <p className="telegram-error" role="alert">{t(`reasons.${error}`, { defaultValue: t("requestError") })}</p>
          <button type="button" className="btn btn-secondary" disabled={busy} onClick={() => void refresh()}>{t("retry")}</button>
        </div>
      )}
      {(busy || (!data && !error)) && <p role="status">{t(data ? "working" : "loading")}</p>}
      {success && !error && !busy && <p role="status">{t("saved")}</p>}
      {data && (
        <fieldset className="telegram-controls" disabled={busy}>
          <legend className="sr-only">Telegram</legend>
          {data.integration.enabled ? <Content data={data} run={run} /> : <p>{t("notConfigured")}</p>}
        </fieldset>
      )}
    </section>
  );
}

function Content({ data, run }: { data: Snapshot; run: Run }) {
  const { pairing, bindings, canManage, documentAnswers } = data.integration;
  if (pairing?.state !== "Verified" || !bindings.some(binding => binding.isOwn))
    return <TelegramSetup key={`${pairing?.id}:${pairing?.generation}`} data={data} run={run} />;

  return (
    <>
      <TelegramGroup data={data} pairing={pairing} run={run} />
      {canManage && <TelegramAssistance data={data} pairing={pairing} run={run} />}
      {canManage && documentAnswers?.available && (
        <TelegramDocumentAnswers familyId={data.familyId} pairing={pairing} current={documentAnswers} run={run} />
      )}
      {canManage && data.assistance.allowed && <TelegramDailySummary key={data.daily.jobRevision} data={data} pairing={pairing} run={run} />}
      {data.assistance.allowed && <TelegramUsageHelp botUsername={pairing.botUsername} />}
    </>
  );
}

export function TelegramSettingsSection() {
  const familyId = useAppSelector(state => state.household.family?.familyId);
  return familyId ? <HouseholdTelegram key={familyId} familyId={familyId} /> : null;
}
