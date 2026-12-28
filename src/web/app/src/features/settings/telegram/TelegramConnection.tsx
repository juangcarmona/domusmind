import { useState } from "react";
import { useTranslation } from "react-i18next";
import { telegramApi } from "./telegramApi";
import type { Snapshot, Run } from "./types";
import { TelegramReason } from "./TelegramReason";

export function TelegramConnection({ data, run }: { data: Snapshot; run: Run }) {
  const { t } = useTranslation("telegram"); const { integration: status, setup } = data;
  const [chatId, setChatId] = useState(setup.suggestedChatId ?? "");
  return <section aria-labelledby="telegram-connection-title">
    <h3 id="telegram-connection-title">{t("groupTitle")}</h3>
    <p>{t("groupHelp")}</p>
    {setup.botUsername && <p>{t("configuredBot")} <a href={`https://t.me/${encodeURIComponent(setup.botUsername)}`} target="_blank" rel="noreferrer">@{setup.botUsername}</a></p>}
    <p>{setup.receiverConnected ? t("receiverReady") : t("receiverWaiting")}</p>
    {setup.problem && <TelegramReason reason={setup.problem} />}
    {status.pairing ? <>
      <p><strong>{status.pairing.chatTitle}</strong> · {t(`states.${status.pairing.state}`, { defaultValue: t("unknownState") })}</p>
      {status.pairing.reason && <TelegramReason reason={status.pairing.reason} />}
      {status.canManage && <button className="btn btn-secondary" type="button" onClick={() => { if (window.confirm(t("disconnectConfirm"))) void run(() => telegramApi.disconnect(data.familyId)); }}>{t("disconnect")}</button>}
    </> : status.canManage ? <form onSubmit={e => { e.preventDefault(); void run(() => telegramApi.pair(data.familyId, chatId)); }} className="telegram-form">
      <label className="settings-field"><span>{t("groupId")}</span><input value={chatId} inputMode="text" pattern="-[0-9]+" maxLength={20} required onChange={e => setChatId(e.target.value)} aria-describedby="telegram-group-hint" /></label>
      <p id="telegram-group-hint">{t("groupIdHelp")}</p>
      <button className="btn btn-primary" type="submit">{t("pair")}</button>
    </form> : <p>{t("managerPairs")}</p>}
  </section>;
}
