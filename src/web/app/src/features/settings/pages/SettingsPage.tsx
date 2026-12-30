import { HomesSettingsSection } from "../homes/HomesSettingsSection";
import { AgentOperationsSection } from "../agents/AgentOperationsSection";
import { useEffect } from "react";
import { useSearchParams } from "react-router-dom";
import { TelegramSettingsSection } from "../telegram/TelegramSettingsSection";
import { useTranslation } from "react-i18next";
import { useAppDispatch, useAppSelector } from "../../../store/hooks";
import { fetchSupportedLanguages } from "../../../store/languagesSlice";
import { SettingsTabs, type SettingsTab } from "../components/SettingsTabs";
import { ProfileSection } from "../components/ProfileSection";
import { HouseholdSettingsSection } from "../components/HouseholdSettingsSection";
import { MembersSettingsSection } from "../components/MembersSettingsSection";
import { AboutSection } from "../components/AboutSection";

const TABS: readonly string[] = ["profile", "household", "people", "homes", "agents", "telegram", "about"] satisfies SettingsTab[];

export function SettingsPage() {
  const { t } = useTranslation("settings");
  const dispatch = useAppDispatch();
  const languagesStatus = useAppSelector((s) => s.languages.status);
  const [params, setParams] = useSearchParams();
  const requestedTab = params.get("tab");
  const activeTab = (requestedTab && TABS.includes(requestedTab) ? requestedTab : "profile") as SettingsTab;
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
        {activeTab === "profile" && <ProfileSection />}
        {activeTab === "household" && <HouseholdSettingsSection />}
        {activeTab === "people" && <MembersSettingsSection />}
        {activeTab === "homes" && <HomesSettingsSection />}
        {activeTab === "agents" && <AgentOperationsSection />}
        {activeTab === "telegram" && <TelegramSettingsSection />}
        {activeTab === "about" && <AboutSection />}
      </div>
    </div>
  );
}
