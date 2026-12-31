import { useTranslation } from "react-i18next";
import { AboutSection } from "../components/AboutSection";

export function AboutPage() {
  const { t } = useTranslation("settings");
  return <div className="page-wrap settings-page">
    <h1 className="page-title">{t("about.title")}</h1>
    <AboutSection />
  </div>;
}
