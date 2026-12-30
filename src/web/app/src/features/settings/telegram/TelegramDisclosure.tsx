import { useTranslation } from "react-i18next";
import type { Disclosures } from "./types";
export function TelegramDisclosure({ value }: { value: Disclosures }) {
  const { t } = useTranslation("telegram");
  return <div className="telegram-disclosure">
    <p>{t("disclosureCore")}</p>
    <p>{t("directProcessing")}</p>
    {value.providers.length > 0 ? <><p>{t("possibleProviders")}</p><ul>{value.providers.map(p => <li key={`${p.name}-${p.model}`}>{p.name} · {p.model} · {p.hosting === "Local" ? t("localProvider") : t("hostedProvider")}</li>)}</ul></> : <p>{t("noProviders")}</p>}
    <p>{t("retention")}</p>
    <details><summary>{t("fullDisclosure")}</summary><p>{value.explanation}</p></details>
  </div>;
}
