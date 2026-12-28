import { useTranslation } from "react-i18next";
export function TelegramReason({ reason }: { reason: string }) {
  const { t } = useTranslation("telegram");
  return <p className="telegram-notice">{t(`reasons.${reason}`, { defaultValue: t("reasonFallback") })}</p>;
}
