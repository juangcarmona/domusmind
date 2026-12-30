import { useTranslation } from "react-i18next";
import { AccountSettingsSection } from "../components/AccountSettingsSection";
import { CalendarSubscriptionsSection } from "../components/CalendarSubscriptionsSection";
import { ConnectedCalendarsSection } from "../components/ConnectedCalendarsSection";
import { GmailConnectionsSection } from "../components/GmailConnectionsSection";
import { ProfileSection } from "../components/ProfileSection";
import { SettingsTabs } from "../components/SettingsTabs";

/** What belongs to the person who is signed in. */
export function AccountPage({ initial }: { initial?: "calendars" }) {
  const { t } = useTranslation("settings");
  return <SettingsTabs title={t("pages.account")} initial={initial} sections={[
    { key: "profile", label: t("pages.profile"), content: <ProfileSection /> },
    { key: "calendars", label: t("pages.calendars"), content: <><ConnectedCalendarsSection /><CalendarSubscriptionsSection /><GmailConnectionsSection /></> },
    { key: "access", label: t("pages.access"), content: <AccountSettingsSection /> },
  ]} />;
}
