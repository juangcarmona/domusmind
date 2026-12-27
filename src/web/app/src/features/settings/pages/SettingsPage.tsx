import { HomesSettingsSection } from "../homes/HomesSettingsSection";
import { AgentOperationsSection } from "../agents/AgentOperationsSection";
import { useEffect } from "react";
import { useSearchParams } from "react-router-dom";
import { TelegramSettingsSection } from "../telegram/TelegramSettingsSection";
import { useTranslation } from "react-i18next";
import { useAppDispatch, useAppSelector } from "../../../store/hooks";
import { fetchSupportedLanguages } from "../../../store/languagesSlice";
import { SettingsTabs, type SettingsTab } from "../components/SettingsTabs";
import { AccountSettingsSection } from "../components/AccountSettingsSection";
import { HouseholdSettingsSection } from "../components/HouseholdSettingsSection";
import { MembersSettingsSection } from "../components/MembersSettingsSection";
import { AboutSection } from "../components/AboutSection";
import { ConnectedCalendarsSection } from "../components/ConnectedCalendarsSection";
import { CalendarSubscriptionsSection } from "../components/CalendarSubscriptionsSection";
import { AreasPage } from "../../areas/pages/AreasPage";

export function SettingsPage({ defaultTab = "household" }: { defaultTab?: SettingsTab }) {
  const { t } = useTranslation("settings");
  const dispatch = useAppDispatch();
  const languagesStatus = useAppSelector((s) => s.languages.status);
  const [params, setParams] = useSearchParams();
  const requestedTab = params.get("tab");
  const activeTab = (["household", "people", "areas", "account", "connectedCalendars", "about", "telegram", "agents", "homes"] as string[]).includes(requestedTab ?? "") ? requestedTab as SettingsTab : defaultTab;
  const setActiveTab = (tab: SettingsTab) => setParams(current => { const next = new URLSearchParams(current); next.set("tab", tab); return next; });

  useEffect(() => {
    if (languagesStatus === "idle") {
      dispatch(fetchSupportedLanguages());
    }
  }, [dispatch, languagesStatus]);

  return (
    <div className="page-wrap">
      <h1 className="page-title">{t("title")}</h1>
      <SettingsTabs active={activeTab} onChange={setActiveTab} />
      <div role="tabpanel" id="settings-panel" aria-labelledby={`settings-tab-${activeTab}`} tabIndex={0}>
        {activeTab === "household" && <HouseholdSettingsSection />}
        {activeTab === "people" && <MembersSettingsSection />}
        {activeTab === "areas" && <AreasPage />}
        {activeTab === "account" && <AccountSettingsSection />}
        {activeTab === "connectedCalendars" && <><ConnectedCalendarsSection /><CalendarSubscriptionsSection /></>}
        {activeTab === "homes" && <HomesSettingsSection />}
        {activeTab === "agents" && <AgentOperationsSection />}
        {activeTab === "telegram" && <TelegramSettingsSection />}
        {activeTab === "about" && <AboutSection />}
      </div>
    </div>
  );
}
