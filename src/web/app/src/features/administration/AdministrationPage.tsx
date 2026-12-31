import { useEffect, useState } from "react";
import { Navigate, Route, Routes } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { SectionTabs } from "../../components/SectionTabs";
import { useAppSelector } from "../../store/hooks";
import { OperatorIsolatedSuricataPage } from "../agents/operator/isolated/OperatorIsolatedSuricataPage";
import { OperatorSuricataPage } from "../agents/operator/OperatorSuricataPage";
import { MaintenancePage } from "../agents/operator/maintenance/MaintenancePage";
import { OperatorPreparationPage } from "../agents/operator/preparation/OperatorPreparationPage";
import { suricataApi } from "../agents/operator/suricataApi";
import { AgentOperationsSection } from "../settings/agents/AgentOperationsSection";
import { HomesSettingsSection } from "../settings/homes/HomesSettingsSection";
import { AgentChangesSection } from "./AgentChangesSection";
import { useOperatorAccess } from "./useOperatorAccess";
import "./administration.css";

/** Where the operator runs the installation. Everyone else is sent back to the Agenda. */
export function AdministrationPage() {
  const { t } = useTranslation("nav");
  const access = useOperatorAccess();
  const hasHousehold = useAppSelector(state => state.household.bootstrapStatus === "ready");
  const suricata = useSuricata(access?.installation === true);

  if (access && !access.installation && !access.machines) return <Navigate to="/agenda" replace />;
  if (access === undefined || suricata === undefined) return <p className="page-wrap" role="status">{t("administrationLoading")}</p>;

  const household = access.installation && hasHousehold;
  const tabs = [
    ...(access.machines || suricata ? [{ to: "/administration/machines", label: t("machines") }] : []),
    ...(household ? [
      { to: "/administration/automations", label: t("automations") },
      { to: "/administration/agents", label: t("agentChanges") },
      { to: "/administration/connections", label: t("connections") },
    ] : []),
  ];

  return <div className="administration-page">
    <header className="administration-header">
      <h1 className="page-title">{t("administration")}</h1>
      <SectionTabs label={t("administration")} tabs={tabs} />
    </header>
    <Routes>
      <Route path="machines" element={access.machines || !suricata ? <MaintenancePage suricata={suricata} />
        : <Navigate to="/administration/machines/suricata" replace />} />
      <Route path="machines/suricata" element={<OperatorSuricataPage />} />
      <Route path="machines/suricata/isolated" element={<OperatorIsolatedSuricataPage />} />
      <Route path="machines/suricata/preparation" element={<OperatorPreparationPage />} />
      {household && <>
        <Route path="automations" element={<AgentOperationsSection />} />
        <Route path="agents/:agentId?" element={<AgentChangesSection />} />
        <Route path="connections" element={<HomesSettingsSection />} />
      </>}
      <Route path="*" element={tabs.length ? <Navigate to={tabs[0].to} replace /> : <p>{t("administrationEmpty")}</p>} />
    </Routes>
  </div>;
}

/** Whether this account owns an enabled Suricata. */
function useSuricata(operator: boolean) {
  const [available, setAvailable] = useState<boolean>();
  useEffect(() => {
    if (!operator) return;
    const controller = new AbortController();
    void suricataApi.profile(controller.signal).then(() => true, () => false).then(result => {
      if (!controller.signal.aborted) setAvailable(result);
    });
    return () => controller.abort();
  }, [operator]);
  return operator ? available : false;
}
