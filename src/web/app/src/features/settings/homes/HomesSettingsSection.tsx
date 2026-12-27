import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import type { ApiError } from "../../../api/request";
import { useAppSelector } from "../../../store/hooks";
import { OperatorHomeSettings } from "./OperatorHomeSettings";
import { homesApi } from "./homesApi";
import "./homes.css";

export function HomesSettingsSection() {
  const familyId = useAppSelector(state => state.household.family?.familyId);
  return familyId ? <HomesSettings key={familyId} familyId={familyId} /> : null;
}

function HomesSettings({ familyId }: { familyId: string }) {
  const { t } = useTranslation("settings");
  const [overview, setOverview] = useState<Awaited<ReturnType<typeof homesApi.list>>>();
  const [issue, setIssue] = useState<number>();
  const [revision, setRevision] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    void homesApi.list(familyId, controller.signal).then(result => {
      if (!controller.signal.aborted) {
        setOverview(result);
        setIssue(undefined);
      }
    }).catch((error: ApiError) => { if (!controller.signal.aborted) setIssue(error.status === 403 ? undefined : error.status ?? 500); });
    return () => controller.abort();
  }, [familyId, revision]);

  return <section className="homes-settings" aria-labelledby="homes-settings-title">
    <h2 className="settings-section-title" id="homes-settings-title">{t("homes.directory.settings")}</h2>
    <p>{t("homes.directory.settingsDescription")} <Link to="/homes">{t("homes.title")}</Link></p>
    {issue && <p role="alert">{t("homes.loadFailed")}{" "}
      <button type="button" className="c-button c-button--ghost" onClick={() => setRevision(value => value + 1)}>
        {t("homes.retry")}
      </button>
    </p>}
    <OperatorHomeSettings householdHomes={overview?.homes} familyId={familyId} onChanged={() => setRevision(value => value + 1)} />
  </section>;
}
