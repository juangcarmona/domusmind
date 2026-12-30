import { useState } from "react";
import { useTranslation } from "react-i18next";
import { telegramApi } from "./telegramApi";
import type { Run, Snapshot } from "./types";

export function TelegramAssistantConsent({ data, run }: { data: Snapshot; run: Run }) {
  const { t } = useTranslation("telegram");
  const [consent, setConsent] = useState(false);
  const { grantId, grantRevision, consentCurrent, assistantAllowed } = data.sharedAgenda;
  const pairing = data.integration.pairing;
  const { providers, revision } = data.reads.disclosures;
  if (!pairing || !consentCurrent || !grantId || grantRevision === null) return null;

  function change(allow: boolean) {
    void run(() => telegramApi.allowAssistant(data.familyId, {
      grantId: grantId!,
      expectedGrantRevision: grantRevision!,
      disclosureRevision: revision,
      allow,
    }));
  }

  return (
    <section className="telegram-shared-agenda" aria-labelledby="telegram-assistant-title">
      <h3 id="telegram-assistant-title">{t("assistant.title")}</h3>
      <p>{t("assistant.scope")}</p>
      {providers.length > 0 ? (
        <ul>
          {providers.map(provider => (
            <li key={`${provider.name}-${provider.model}`}>
              {provider.name} · {provider.model} · {t(provider.hosting === "Local" ? "localProvider" : "hostedProvider")}
            </li>
          ))}
        </ul>
      ) : <p>{t("assistant.noProvider")}</p>}
      {assistantAllowed ? (
        <div className="telegram-form">
          <p role="status">{t("assistant.allowed")}</p>
          <button type="button" className="btn btn-secondary" onClick={() => change(false)}>{t("assistant.withdraw")}</button>
        </div>
      ) : providers.length > 0 && (
        <form className="telegram-form" onSubmit={(event) => {
          event.preventDefault();
          if (consent) change(true);
        }}>
          <label className="telegram-check">
            <input type="checkbox" checked={consent} onChange={(event) => setConsent(event.target.checked)} />
            {t("assistant.consent", { group: pairing.chatTitle })}
          </label>
          <button type="submit" className="btn btn-primary" disabled={!consent}>{t("assistant.allow")}</button>
        </form>
      )}
    </section>
  );
}
