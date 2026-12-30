import { useTranslation } from "react-i18next";
import { TelegramPdfCaptions } from "../../documents/TelegramPdfCaptions";

export function TelegramUsageHelp({ botUsername }: { botUsername: string }) {
  const { t } = useTranslation("telegram");
  const bot = `@${botUsername}`;
  return (
    <details className="telegram-card">
      <summary>{t("usage.title")}</summary>
      <ul>
        <li>{bot} ¿Qué tenemos mañana?</li>
        <li>{bot} ¿Qué falta por comprar?</li>
        <li>{bot} Apúntame dentista el jueves a las 18:30</li>
        <li>/today · /tomorrow · /lists</li>
      </ul>
      <p>{t("usage.documents")}</p>
      <TelegramPdfCaptions botUsername={botUsername} />
    </details>
  );
}
