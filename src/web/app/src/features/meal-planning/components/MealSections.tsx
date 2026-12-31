import { useTranslation } from "react-i18next";
import { SectionTabs } from "../../../components/SectionTabs";

export function MealSections() {
  const { t } = useTranslation("nav");
  return <SectionTabs label={t("mealPlanning")} tabs={[
    { to: "/meal-planning", label: t("mealWeek") },
    { to: "/recipes", label: t("recipes") },
  ]} />;
}
