import { useTranslation } from "react-i18next";
import { DisconnectButton } from "./TelegramSetup";
import { telegramApi } from "./telegramApi";
import type { Pairing, Run, Snapshot } from "./types";

export function TelegramGroup({ data, pairing, run }: { data: Snapshot; pairing: Pairing; run: Run }) {
  const { t } = useTranslation("telegram");
  return (
    <section className="telegram-card" aria-labelledby="telegram-group-title">
      <h3 id="telegram-group-title">{pairing.chatTitle}</h3>
      <p role="status">{t("group.linked", { bot: pairing.botUsername, count: data.integration.bindings.length })}</p>
      <details>
        <summary>{t("group.change")}</summary>
        <div className="telegram-actions">
          <button type="button" className="btn btn-secondary" onClick={() => {
            if (window.confirm(t("group.unlinkMeConfirm"))) void run(() => telegramApi.revokeIdentity(data.familyId));
          }}>{t("group.unlinkMe")}</button>
          {data.integration.canManage && <DisconnectButton familyId={data.familyId} run={run} />}
        </div>
      </details>
    </section>
  );
}
