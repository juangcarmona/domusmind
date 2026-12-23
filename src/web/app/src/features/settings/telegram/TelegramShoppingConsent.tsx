import { useState } from "react";
import { useTranslation } from "react-i18next";
import { telegramApi } from "./telegramApi";
import type { Pairing, Run, ShoppingActionSettings } from "./types";

export function TelegramShoppingConsent({ familyId, pairing, current, run }: {
  familyId: string; pairing: Pairing; current: ShoppingActionSettings; run: Run;
}) {
  const { t } = useTranslation("telegram");
  const [consent, setConsent] = useState(false);
  if (!current.available && !current.enabled) return null;
  const verified = pairing.state === "Verified";

  function change(enabled: boolean) {
    void run(() => telegramApi.setShoppingAction(familyId, {
      pairingId: pairing.id,
      pairingGeneration: pairing.generation,
      expectedRevision: current.revision,
      enabled,
    }));
  }

  return (
    <section className="telegram-shared-agenda" aria-labelledby="telegram-shopping-title">
      <h3 id="telegram-shopping-title">{t("shopping.title")}</h3>
      <p>{t("shopping.scope")}</p>
      {!verified && <p>{t("shopping.needsGroup")}</p>}
      {!current.available && <p>{t("shopping.unavailable")}</p>}
      {current.enabled ? (
        <div className="telegram-form">
          <p role="status">{t("shopping.enabled")}</p>
          {current.available && <p>{t("shopping.example", { bot: pairing.botUsername })}</p>}
          <button type="button" className="btn btn-secondary" onClick={() => change(false)}>{t("shopping.revoke")}</button>
        </div>
      ) : verified && current.available && (
        <form className="telegram-form" onSubmit={(event) => {
          event.preventDefault();
          if (consent) change(true);
        }}>
          <label className="telegram-check">
            <input type="checkbox" checked={consent} onChange={(event) => setConsent(event.target.checked)} />
            {t("shopping.consent", { group: pairing.chatTitle })}
          </label>
          <button type="submit" className="btn btn-primary" disabled={!consent}>{t("shopping.enable")}</button>
        </form>
      )}
    </section>
  );
}
