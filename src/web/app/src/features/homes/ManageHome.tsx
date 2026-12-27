import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { HomeSettingsCard } from "../settings/homes/HomeSettingsCard";
import { homesApi } from "../settings/homes/homesApi";

export function ManageHome({ familyId, homeId, onChanged }: { familyId: string; homeId: string; onChanged: () => void }) {
  const { t } = useTranslation("settings");
  const [overview, setOverview] = useState<Awaited<ReturnType<typeof homesApi.list>>>();
  const [failed, setFailed] = useState(false);
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    void homesApi.list(familyId, controller.signal).then(result => {
      if (!controller.signal.aborted) {
        setOverview(result);
        setFailed(false);
      }
    }).catch(() => { if (!controller.signal.aborted) setFailed(true); });
    return () => controller.abort();
  }, [familyId, attempt]);

  const homes = overview?.homes.filter(home => home.homeId === homeId);
  const refresh = () => setAttempt(value => value + 1);
  return <section className="homes-settings" aria-labelledby="home-management-title">
    <h2 id="home-management-title">{t("homes.directory.manage")}</h2>
    {failed ? <p role="alert">{t("homes.loadFailed")}{" "}
      <button type="button" className="c-button c-button--ghost" onClick={refresh}>{t("homes.retry")}</button>
    </p> : !overview ? <p role="status">{t("homes.loading")}</p>
      : !homes?.length ? <p>{t("homes.directory.notFound")}</p>
      : homes.map(home => <HomeSettingsCard key={home.id} familyId={familyId} home={home} disclosure={overview.disclosure}
        refresh={() => { refresh(); onChanged(); }} />)}
  </section>;
}
