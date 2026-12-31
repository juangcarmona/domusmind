import { useTranslation } from "react-i18next";
import { SectionTabs } from "../../components/SectionTabs";

export function ChatSections() {
  const { t } = useTranslation("nav");
  return <SectionTabs label={t("chats")} tabs={[
    { to: "/chats", label: t("conversations"), end: true },
    { to: "/agents", label: t("agents") },
  ]} />;
}
