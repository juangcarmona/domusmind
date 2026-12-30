import { useTranslation } from "react-i18next";
import { telegramApi } from "./telegramApi";
import type { DocumentAnswerSettings, Pairing, Run } from "./types";

export function TelegramDocumentAnswers({ familyId, pairing, current, run }: {
  familyId: string; pairing: Pairing; current: DocumentAnswerSettings; run: Run;
}) {
  const { t } = useTranslation("telegram");

  function change(enabled: boolean) {
    void run(() => telegramApi.setDocumentAnswers(familyId, {
      pairingId: pairing.id,
      pairingGeneration: pairing.generation,
      expectedRevision: current.revision,
      enabled,
      disclosureRevision: current.disclosureRevision,
    }));
  }

  return (
    <section className="telegram-card" aria-labelledby="telegram-documents-title">
      <h3 id="telegram-documents-title">{t("documentAnswers.title")}</h3>
      <p>{t("documentAnswers.scope")}</p>
      <p role="status">{t(current.familyPdfIntakeApproved ? "documentAnswers.enabled"
        : current.enabled ? "documentAnswers.review" : "documentAnswers.disabled")}</p>
      <div className="telegram-actions">
        {!current.familyPdfIntakeApproved && (
          <button type="button" className="btn btn-primary" onClick={() => change(true)}>
            {t("documentAnswers.enable")}
          </button>
        )}
        {current.enabled && (
          <button type="button" className="btn btn-secondary" onClick={() => change(false)}>
            {t("documentAnswers.disable")}
          </button>
        )}
      </div>
    </section>
  );
}
