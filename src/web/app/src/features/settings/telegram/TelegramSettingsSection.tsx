import { useTranslation } from "react-i18next";
import { useAppSelector } from "../../../store/hooks";
import { useTelegramSettings } from "./useTelegramSettings";
import { TelegramConnection } from "./TelegramConnection";
import { TelegramIdentity } from "./TelegramIdentity";
import { TelegramAudience } from "./TelegramAudience";
import { TelegramReadGrant } from "./TelegramReadGrant";
import { TelegramAssistantConsent } from "./TelegramAssistantConsent";
import { TelegramSharedAgenda } from "./TelegramSharedAgenda";
import { TelegramShoppingConsent } from "./TelegramShoppingConsent";
import { TelegramDocumentAnswers } from "./TelegramDocumentAnswers";
import { TelegramUsageHelp } from "./TelegramUsageHelp";
import { TelegramJobs } from "./TelegramJobs";
import "./telegram.css";

function HouseholdTelegram({ familyId }: { familyId: string }) {
  const { t } = useTranslation("telegram"); const { data, busy, error, success, refresh, run } = useTelegramSettings(familyId);
  return <section className="settings-section telegram-settings" aria-labelledby="telegram-title" aria-busy={busy}>
    <h2 id="telegram-title" className="settings-section-title">Telegram</h2><p>{t("intro")}</p>
    <div className="telegram-actions"><button className="btn btn-secondary" type="button" disabled={busy} onClick={() => void refresh()}>{t("refresh")}</button>{busy && <span role="status">{t("working")}</span>}</div>
    {error && <p className="telegram-error" role="alert">{t(`reasons.${error}`, { defaultValue: t("requestError") })}</p>}
    {success && (!error || success === "sharedAgenda.zoneSaved") && <p role="status">{t(success)}</p>}
    {!data && !error && <p role="status">{t("loading")}</p>}
    {data && <fieldset className="telegram-controls" disabled={busy}>
      <legend className="sr-only">{t("configuration")}</legend>
      {!data.integration.enabled && <p>{t("notConfigured")}</p>}
      {data.integration.canManage && (
        <TelegramSharedAgenda
          key={`${data.sharedAgenda.timeZone}:${data.integration.pairing?.generation}:${data.sharedAgenda.grantId}:${data.sharedAgenda.grantRevision}:${data.sharedAgenda.jobRevision}:${data.sharedAgenda.legacyPublication?.id}:${data.sharedAgenda.legacyPublication?.revision}:${data.sharedAgenda.legacyTransitionBlock}`}
          data={data} run={run}
        />
      )}
      {data.integration.canManage && (
        <TelegramAssistantConsent key={`${data.sharedAgenda.grantId}-${data.sharedAgenda.grantRevision}`} data={data} run={run} />
      )}
      {data.integration.canManage && data.integration.pairing && data.integration.shoppingAction && (
        <TelegramShoppingConsent
          key={JSON.stringify([data.integration.pairing.id, data.integration.pairing.generation, data.integration.shoppingAction.revision])}
          familyId={data.familyId} pairing={data.integration.pairing} current={data.integration.shoppingAction} run={run}
        />
      )}
      {data.integration.canManage && data.integration.pairing && data.integration.documentAnswers && (
        <TelegramDocumentAnswers
          familyId={data.familyId} pairing={data.integration.pairing} current={data.integration.documentAnswers} run={run}
        />
      )}
      {data.integration.enabled && (
        <>
          {!data.integration.canManage && <p>{t("memberHelp")}</p>}
          {data.integration.pairing?.state === "Verified" && data.integration.bindings.some(binding => binding.isOwn) && (
            <TelegramUsageHelp botUsername={data.integration.pairing.botUsername} />
          )}
          {(data.integration.pairing?.state !== "Verified" || !data.integration.bindings.some(binding => binding.isOwn)) && (
            <ol className="telegram-steps">
              <li><TelegramConnection data={data} run={run} /></li>
              <li><TelegramIdentity key={data.integration.pairing?.id ?? "none"} data={data} run={run} /></li>
              {data.integration.canManage && (
                <li><TelegramAudience key={`${data.integration.pairing?.generation}:${data.integration.bindings.map(x => x.id).join()}`} data={data} run={run} /></li>
              )}
            </ol>
          )}
          <details className="telegram-existing">
            <summary>{t("sharedAgenda.existingSettings")}</summary>
            {data.integration.pairing?.state === "Verified" && data.integration.bindings.some(binding => binding.isOwn) && (
              <>
                <TelegramConnection data={data} run={run} />
                <TelegramIdentity data={data} run={run} />
                {data.integration.canManage && <TelegramAudience data={data} run={run} />}
              </>
            )}
            {data.integration.canManage && <>
              <TelegramReadGrant key={`${data.reads.disclosures.revision}:${data.reads.grant?.id}`} data={data} run={run} />
              <TelegramJobs data={data} run={run} />
            </>}
          </details>
        </>
      )}
      {!data.integration.enabled && data.integration.canManage && data.publications.jobs.length > 0 && (
        <details className="telegram-existing">
          <summary>{t("sharedAgenda.existingSettings")}</summary>
          <TelegramJobs data={data} run={run} />
        </details>
      )}
    </fieldset>}
    <p>{t("herdBoundary")}</p>
  </section>;
}
export function TelegramSettingsSection() {
  const familyId = useAppSelector(s => s.household.family?.familyId);
  return familyId ? <HouseholdTelegram key={familyId} familyId={familyId} /> : null;
}
