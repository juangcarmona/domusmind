import { useEffect } from "react";
import { useTranslation } from "react-i18next";
import { Routes, Route, Navigate, useLocation } from "react-router-dom";
import { useAppDispatch, useAppSelector } from "../store/hooks";
import i18nSingleton from "../i18n";
import { bootstrapHousehold } from "../store/householdSlice";
import { AppShell } from "../components/AppShell";
import { SplashScreen } from "../components/SplashScreen";
import { OnboardingPage } from "../features/onboarding/pages/OnboardingPage";
import { AreaDetailPage } from "../features/areas/pages/AreaDetailPage";
import { AreasPage } from "../features/areas/pages/AreasPage";
import { HomesPage } from "../features/homes/HomesPage";
import { AgendaPage } from "../features/agenda/pages/AgendaPage";
import { ListsPage } from "../features/lists/pages/ListsPage";
import { MealPlanningPage } from "../features/meal-planning/pages/MealPlanningPage";
import { RecipesPage } from "../features/recipe-library/pages/RecipesPage";
import { TelegramDocumentImportsPage } from "../features/documents/TelegramDocumentImportsPage";
import { DocumentContentSearchPage } from "../features/documents/DocumentContentSearchPage";
import { DocumentsPage } from "../features/documents/DocumentsPage";
import { AdministrationPage } from "../features/administration/AdministrationPage";
import { AboutPage } from "../features/settings/pages/AboutPage";
import { AccountPage } from "../features/settings/pages/AccountPage";
import { FamilySettingsPage } from "../features/settings/pages/FamilySettingsPage";
import { movedAddress } from "./movedAddress";
import { AgentsPage } from "../features/agents/AgentsPage";
import { PersonalAgentChatPage } from "../features/agents/personal/PersonalAgentChatPage";
import { ChatsPage } from "../features/chats/pages/ChatsPage";
import { AssetsPage } from "../features/assets/AssetsPage";

/**
 * Manages household bootstrap and i18n sync, then renders the shell-wrapped route tree.
 * Only rendered after the user is authenticated.
 */
export function AuthedRoutes() {
  const dispatch = useAppDispatch();
  const { t } = useTranslation("common");
  const location = useLocation();
  const bootstrapStatus = useAppSelector((s) => s.household.bootstrapStatus);
  const uiLanguage = useAppSelector((s) => s.ui.language);

  useEffect(() => {
    dispatch(bootstrapHousehold());
  }, [dispatch]);

  // Keep i18n in sync with Redux language state.
  // Uses the stable singleton — NOT useTranslation's i18n — to avoid re-firing on
  // every language switch (the hook reference changes, which would create a loop).
  useEffect(() => {
    i18nSingleton.changeLanguage(uiLanguage);
  }, [uiLanguage]);  

  const moved = movedAddress(location.pathname, location.search);
  if (moved) return <Navigate to={moved} replace />;

  if (bootstrapStatus === "idle" || bootstrapStatus === "loading") {
    return <SplashScreen />;
  }

  // An operator need not be a household member to run the installation.
  if (location.pathname.startsWith("/administration") && bootstrapStatus !== "ready") {
    return <Routes><Route path="/administration/*" element={<AdministrationPage />} /></Routes>;
  }

  if (bootstrapStatus === "needsOnboarding") {
    return (
      <Routes>
        <Route path="*" element={<OnboardingPage />} />
      </Routes>
    );
  }

  if (bootstrapStatus === "error") {
    return (
      <main className="auth-wrap">
        <div className="auth-card">
          <h1>{t("householdLoadFailed")}</h1>
          <p role="alert">{t("householdLoadRetryHelp")}</p>
          <button type="button" className="btn auth-submit" onClick={() => dispatch(bootstrapHousehold())}>
            {t("retry")}
          </button>
        </div>
      </main>
    );
  }

  return (
    <AppShell>
      <Routes>
        {/* Primary surfaces */}
        <Route path="/agenda" element={<AgendaPage />} />
        <Route path="/chats" element={<ChatsPage />} />
        <Route path="/chats/personal/:agentId" element={<PersonalAgentChatPage />} />
        <Route path="/agents/:agentId?" element={<AgentsPage />} />
        <Route path="/agenda/members/:memberId" element={<AgendaPage />} />
        <Route path="/lists" element={<ListsPage />} />
        <Route path="/documents" element={<DocumentsPage />} />
        <Route path="/documents/telegram-imports" element={<TelegramDocumentImportsPage />} />
        <Route path="/documents/search" element={<DocumentContentSearchPage />} />
        <Route path="/documents/:documentId" element={<DocumentsPage />} />
        <Route path="/lists/:listId" element={<ListsPage />} />
        <Route path="/meal-planning" element={<MealPlanningPage />} />
        <Route path="/meal-planning/:weekStart" element={<MealPlanningPage />} />
        <Route path="/recipes" element={<RecipesPage />} />
        <Route path="/areas" element={<AreasPage />} />
        <Route path="/areas/:areaId" element={<AreaDetailPage />} />
        <Route path="/assets/:assetId?" element={<AssetsPage />} />
        <Route path="/homes" element={<HomesPage />} />
        <Route path="/homes/:homeId" element={<HomesPage />} />
        <Route path="/homes/:homeId/manage" element={<HomesPage manage />} />
        <Route path="/account" element={<AccountPage />} />
        <Route path="/family-settings" element={<FamilySettingsPage />} />
        <Route path="/administration/*" element={<AdministrationPage />} />
        <Route path="/about" element={<AboutPage />} />
        <Route path="/settings/oauth/outlook/callback" element={<AccountPage initial="calendars" />} />
        <Route path="/settings/oauth/gmail/callback" element={<AccountPage initial="calendars" />} />
        <Route path="/settings/oauth/google-calendar/callback" element={<AccountPage initial="calendars" />} />

        {/* Default redirect */}
        <Route path="/" element={<Navigate to="/agenda" replace />} />

        {/* Catch-all */}
        <Route path="*" element={<Navigate to="/agenda" replace />} />
      </Routes>
    </AppShell>
  );
}
