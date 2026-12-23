import { useTranslation } from "react-i18next";
import { TelegramPdfCaptions } from "../../documents/TelegramPdfCaptions";

export function TelegramUsageHelp({ botUsername }: { botUsername: string }) {
  const { t } = useTranslation("telegram");
  return (
    <details className="telegram-existing">
      <summary>{t("usage.title")}</summary>
      <p>{t("usage.request")} <code>@{botUsername} ayuda</code></p>
      <ul>
        <li><code>@{botUsername} ¿Qué toca hoy?</code></li>
        <li><code>@{botUsername} ¿Qué falta por comprar?</code></li>
        <li><code>@{botUsername} ¿Qué tenemos en el inventario?</code></li>
        <li><code>@{botUsername} ¿Qué dice el menú?</code></li>
      </ul>
      <p>{t("usage.documents")}</p>
      <TelegramPdfCaptions botUsername={botUsername} />
    </details>
  );
}
