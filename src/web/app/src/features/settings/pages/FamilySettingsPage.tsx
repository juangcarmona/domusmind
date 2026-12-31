import { useTranslation } from "react-i18next";
import { useAppSelector } from "../../../store/hooks";
import { FamilyStorageSection } from "../components/FamilyStorageSection";
import { HouseholdSettingsSection } from "../components/HouseholdSettingsSection";
import { MembersManagementSection } from "../components/MembersManagementSection";
import { ModelsInUseSection } from "../components/ModelsInUseSection";
import { SettingsTabs, type SettingsSection } from "../components/SettingsTabs";
import { TelegramSettingsSection } from "../telegram/TelegramSettingsSection";
import { useSupportedLanguages } from "../useSupportedLanguages";

/** What affects the whole family. */
export function FamilySettingsPage() {
  const { t } = useTranslation("settings");
  const familyId = useAppSelector(state => state.household.family?.familyId);
  const isManager = useAppSelector(state => state.household.members.some(member => member.isCurrentUser && member.isManager));
  useSupportedLanguages();
  if (!familyId) return null;

  const storage: SettingsSection = { key: "storage", label: t("pages.storage"), content: <FamilyStorageSection familyId={familyId} /> };
  return <SettingsTabs title={t("pages.family")} sections={[
    { key: "household", label: t("household.title"), content: <HouseholdSettingsSection /> },
    { key: "people", label: t("people.title"), content: <MembersManagementSection /> },
    { key: "telegram", label: "Telegram", content: <TelegramSettingsSection /> },
    ...(isManager ? [storage] : []),
    { key: "models", label: t("pages.models"), content: <ModelsInUseSection key={familyId} familyId={familyId} /> },
  ]} />;
}
