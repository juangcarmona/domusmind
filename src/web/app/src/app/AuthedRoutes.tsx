import { useEffect } from "react";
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
import { SettingsPage } from "../features/settings/pages/SettingsPage";
import { AgendaPage } from "../features/agenda/pages/AgendaPage";
import { ListsPage } from "../features/lists/pages/ListsPage";
import { MealPlanningPage } from "../features/meal-planning/pages/MealPlanningPage";
import { RecipesPage } from "../features/recipe-library/pages/RecipesPage";
import { TelegramDocumentImportsPage } from "../features/documents/TelegramDocumentImportsPage";
import { DocumentContentSearchPage } from "../features/documents/DocumentContentSearchPage";
import { DocumentsPage } from "../features/documents/DocumentsPage";
import { MaintenancePage } from "../features/agents/operator/maintenance/MaintenancePage";
import { OperatorSuricataPage } from "../features/agents/operator/OperatorSuricataPage";
import { OperatorIsolatedSuricataPage } from "../features/agents/operator/isolated/OperatorIsolatedSuricataPage";
import { OperatorPreparationPage } from "../features/agents/operator/preparation/OperatorPreparationPage";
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

  // An operator need not be a household member to inspect their own machine.
  if (location.pathname === "/agents/operator/maintenance" && bootstrapStatus !== "ready") return <MaintenancePage />;
  if (location.pathname === "/chats/operator/suricata" && bootstrapStatus !== "ready") return <OperatorSuricataPage />;
  if (location.pathname === "/chats/operator/suricata/isolated" && bootstrapStatus !== "ready") return <OperatorIsolatedSuricataPage />;
  if (location.pathname === "/chats/operator/suricata/preparation" && bootstrapStatus !== "ready") return <OperatorPreparationPage />;

  if (bootstrapStatus === "idle" || bootstrapStatus === "loading") {
    return <SplashScreen />;
  }

  if (bootstrapStatus === "needsOnboarding") {
    return (
      <Routes>
        <Route path="*" element={<OnboardingPage />} />
      </Routes>
    );
  }

  if (bootstrapStatus !== "ready") {
    return <SplashScreen />;
  }

  return (
    <AppShell>
      <Routes>
        {/* Primary surfaces */}
        <Route path="/agenda" element={<AgendaPage />} />
        <Route path="/agents/operator/maintenance" element={<MaintenancePage />} />
        <Route path="/chats/operator/suricata" element={<OperatorSuricataPage />} />
        <Route path="/chats/operator/suricata/isolated" element={<OperatorIsolatedSuricataPage />} />
        <Route path="/chats/operator/suricata/preparation" element={<OperatorPreparationPage />} />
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
        <Route path="/settings" element={<SettingsPage />} />
        <Route path="/settings/oauth/outlook/callback" element={<SettingsPage />} />

        {/* Default redirect */}
        <Route path="/" element={<Navigate to="/agenda" replace />} />

        {/* Legacy redirects — consolidated in one place */}
        {/* Removed legacy redirects as they are no longer needed */}

        {/* Catch-all */}
        <Route path="*" element={<Navigate to="/agenda" replace />} />
      </Routes>
    </AppShell>
  );
}
