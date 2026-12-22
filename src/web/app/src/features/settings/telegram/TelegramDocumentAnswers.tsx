import { useTranslation } from "react-i18next";
import { telegramApi } from "./telegramApi";
import type { DocumentAnswerSettings, Pairing, Run } from "./types";

export function TelegramDocumentAnswers({ familyId, pairing, current, run }: {
  familyId: string; pairing: Pairing; current: DocumentAnswerSettings; run: Run;
}) {
  const { t } = useTranslation("telegram");
  const verified = pairing.state === "Verified";

  function change() {
    void run(() => telegramApi.setDocumentAnswers(familyId, {
      pairingId: pairing.id,
      pairingGeneration: pairing.generation,
      expectedRevision: current.revision,
      enabled: !current.enabled,
    }));
  }

  return (
    <section className="telegram-shared-agenda" aria-labelledby="telegram-documents-title">
      <h3 id="telegram-documents-title">{t("documentAnswers.title")}</h3>
      <p>{t("documentAnswers.scope", { group: pairing.chatTitle })}</p>
      {!verified && <p>{t("documentAnswers.needsGroup")}</p>}
      {!current.available && <p>{t("documentAnswers.unavailable")}</p>}
      <p role="status">{t(current.enabled ? "documentAnswers.enabled" : "documentAnswers.disabled")}</p>
      {(current.enabled || (verified && current.available)) && (
        <button type="button" className={current.enabled ? "btn btn-secondary" : "btn btn-primary"} onClick={change}>
          {t(current.enabled ? "documentAnswers.disable" : "documentAnswers.enable")}
        </button>
      )}
    </section>
  );
}
