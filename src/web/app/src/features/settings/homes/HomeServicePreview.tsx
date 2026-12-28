import { useState } from "react";
import { useTranslation } from "react-i18next";
import { operatorHomesApi, type OperatorHome } from "./operatorHomesApi";

export function HomeServicePreview({ home }: { home: OperatorHome }) {
  const { t } = useTranslation("settings");
  const [working, setWorking] = useState(false);
  const [result, setResult] = useState<{ available: boolean; services: string[] }>();

  async function check() {
    setWorking(true);
    setResult(undefined);
    try {
      setResult(await operatorHomesApi.compatibleServices(home.id, home.revision));
    } catch {
      setResult({ available: false, services: [] });
    } finally { setWorking(false); }
  }

  return <section className="home-entity-form">
    <button className="c-button c-button--ghost" type="button" disabled={working} onClick={() => { void check(); }}>
      {t("homes.operator.checkServices")}
    </button>
    <div aria-live="polite">
      {working && <p>{t("homes.operator.checkingServices")}</p>}
      {result?.available && <>
        <p>{t(result.services.length ? "homes.operator.servicesAdvertised" : "homes.operator.servicesEmpty")}</p>
        {!!result.services.length && <ul>{result.services.map(service => <li key={service}><code>{service}</code></li>)}</ul>}
      </>}
      {result && !result.available && <p>{t("homes.operator.servicesUnavailable")}</p>}
    </div>
  </section>;
}
