import { useEffect, useState } from "react";
import { Navigate, Route, Routes } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { SectionTabs } from "../../components/SectionTabs";
import { useAppSelector } from "../../store/hooks";
import { OperatorIsolatedSuricataPage } from "../agents/operator/isolated/OperatorIsolatedSuricataPage";
import { OperatorSuricataPage } from "../agents/operator/OperatorSuricataPage";
import { OperatorPreparationPage } from "../agents/operator/preparation/OperatorPreparationPage";
import { suricataApi } from "../agents/operator/suricataApi";
import { AgentOperationsSection } from "../settings/agents/AgentOperationsSection";
import { HomesSettingsSection } from "../settings/homes/HomesSettingsSection";
import { AgentChangesSection } from "./AgentChangesSection";
import { useIsOperator } from "./useIsOperator";
import "./administration.css";

/** Where the operator runs the installation. Everyone else is sent back to the Agenda. */
export function AdministrationPage() {
  const { t } = useTranslation("nav");
  const operator = useIsOperator();
  const hasHousehold = useAppSelector(state => state.household.bootstrapStatus === "ready");
  const machines = useMachinesAvailable(operator === true);

  if (operator === false) return <Navigate to="/agenda" replace />;
  if (operator === undefined || machines === undefined) return <p className="page-wrap" role="status">{t("administrationLoading")}</p>;

  const tabs = [
    ...(machines ? [{ to: "/administration/machines", label: t("machines") }] : []),
    ...(hasHousehold ? [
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
      <Route path="machines" element={<OperatorSuricataPage />} />
      <Route path="machines/isolated" element={<OperatorIsolatedSuricataPage />} />
      <Route path="machines/preparation" element={<OperatorPreparationPage />} />
      {hasHousehold && <>
        <Route path="automations" element={<AgentOperationsSection />} />
        <Route path="agents/:agentId?" element={<AgentChangesSection />} />
        <Route path="connections" element={<HomesSettingsSection />} />
      </>}
      <Route path="*" element={tabs.length ? <Navigate to={tabs[0].to} replace /> : <p>{t("administrationEmpty")}</p>} />
    </Routes>
  </div>;
}

/** An operator sees Machines when they own an enabled Suricata. */
function useMachinesAvailable(operator: boolean) {
  const [available, setAvailable] = useState<boolean>();
  useEffect(() => {
    if (!operator) return;
    const controller = new AbortController();
    void suricataApi.profile(controller.signal).then(() => true, () => false).then(result => {
      if (!controller.signal.aborted) setAvailable(result);
    });
    return () => controller.abort();
  }, [operator]);
  return available;
}
