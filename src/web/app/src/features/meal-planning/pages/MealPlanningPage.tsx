// Meal Planning surface — weekly view.
// /meal-planning              — current week (derived from household first-day-of-week setting)
// /meal-planning/:weekStart   — specific week (ISO date aligned to household week start)

import { useEffect, useState, useCallback } from "react";
import { Link, useParams, useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { useAppDispatch, useAppSelector } from "../../../store/hooks";
import {
  fetchMealPlan,
  createMealPlan,
  updateMealSlot,
  advanceMealPlan,
  copyFromPreviousWeek,
  requestShoppingList,
  fetchFamilyRecipes,
  createRecipe,
  setCurrentWeek,
  clearShoppingListStatus,
  clearCopyError,
  clearCreateError,
} from "../../../store/mealPlanningSlice";
import { addDays, startOfWeek, toIsoDate } from "../../agenda-today/utils/dateUtils";
import { useIsMobile } from "../../../hooks/useIsMobile";
import { ConfirmDialog } from "../../../components/ConfirmDialog";
import { PageHeader } from "../../../components/PageHeader";
import { InspectorPanel } from "../../../components/InspectorPanel";
import { BottomSheetDetail } from "../../../components/BottomSheetDetail";
import { MealSections } from "../components/MealSections";
import { WeekNavigator } from "../components/WeekNavigator";
import { WeekGrid } from "../components/WeekGrid";
import { SlotInspectorContent, type SlotContent } from "../components/SlotInspectorContent";
import { CreateRecipeModal } from "../components/CreateRecipeModal";
import type { MealSlotDetail } from "../../../api/types/mealPlanningTypes";
import "../meal-planning.css";

function slotKey(slot: MealSlotDetail): string {
  return `${slot.dayOfWeek}:${slot.mealType}`;
}

export function MealPlanningPage() {
  const { weekStart: routeWeekStart } = useParams<{ weekStart?: string }>();
  const navigate = useNavigate();
  const { t } = useTranslation("mealPlanning");
  const dispatch = useAppDispatch();
  const isMobile = useIsMobile();

  const family = useAppSelector((s) => s.household.family);
  const firstDayOfWeek = family?.firstDayOfWeek ?? null;

  const {
    currentPlan,
    planStatus,
    planError,
    currentWeekStart,
    recipes,
    recipesStatus,
    updateSlotStatus,
    lifecycleStatus,
    createRecipeStatus,
    createError,
    copyStatus,
    copyError,
    shoppingListStatus,
  } = useAppSelector((s) => s.mealPlanning);

  const [selectedSlot, setSelectedSlot] = useState<MealSlotDetail | null>(null);
  const [showCreateRecipe, setShowCreateRecipe] = useState(false);
  const [confirmFinish, setConfirmFinish] = useState(false);
  const [createRecipeError, setCreateRecipeError] = useState<string | null>(null);

  // Resolve current week from household setting (Agenda uses the same utility)
  const currentHouseholdWeekStart = toIsoDate(startOfWeek(new Date(), firstDayOfWeek));

  // Sync route param → store week
  const weekStart = routeWeekStart ?? currentHouseholdWeekStart;
  useEffect(() => {
    if (weekStart !== currentWeekStart) {
      dispatch(setCurrentWeek(weekStart));
      // eslint-disable-next-line react-hooks/set-state-in-effect -- state is synchronised from props or an API inside the effect; pre-dates the React Compiler rule; owner: juangcarmona; review: 2027-03-31
      setSelectedSlot(null);
    }
  }, [weekStart, currentWeekStart, dispatch]);

  // Fetch plan whenever week or family changes
  useEffect(() => {
    if (!family?.familyId) return;
    dispatch(fetchMealPlan({ familyId: family.familyId, weekStart }));
  }, [family?.familyId, weekStart, dispatch]);

  // The library changes on its own page, so its recipes are read again each time this one opens
  useEffect(() => {
    if (!family?.familyId) return;
    dispatch(fetchFamilyRecipes(family.familyId));
  }, [family?.familyId, dispatch]);

  // Keep selectedSlot in sync after plan update (re-find by composite key)
  useEffect(() => {
    if (!selectedSlot || !currentPlan) return;
    const key = slotKey(selectedSlot);
    const updated = currentPlan.slots.find((s) => slotKey(s) === key);
    // eslint-disable-next-line react-hooks/set-state-in-effect -- state is synchronised from props or an API inside the effect; pre-dates the React Compiler rule; owner: juangcarmona; review: 2027-03-31
    if (updated) setSelectedSlot(updated);
  }, [currentPlan]); // eslint-disable-line react-hooks/exhaustive-deps

  // ── Navigation ─────────────────────────────────────────────────────────────

  function navigateWeek(direction: "prev" | "next") {
    navigate(`/meal-planning/${addDays(weekStart, direction === "next" ? 7 : -7)}`);
    dispatch(clearCopyError());
    dispatch(clearCreateError());
  }

  // ── Actions ────────────────────────────────────────────────────────────────

  function handleCreatePlan() {
    if (!family?.familyId) return;
    dispatch(clearCreateError());
    dispatch(createMealPlan({ familyId: family.familyId, weekStart }));
  }

  function handleCopyFromPreviousWeek() {
    if (!family?.familyId) return;
    dispatch(clearCopyError());
    dispatch(copyFromPreviousWeek({ familyId: family.familyId, weekStart }));
  }

  function handleAdvancePlan(action: "activate" | "finish") {
    if (!currentPlan || !family?.familyId) return;
    setConfirmFinish(false);
    dispatch(advanceMealPlan({ planId: currentPlan.planId, action, familyId: family.familyId, weekStart }));
  }

  async function handleRequestShoppingList() {
    if (!currentPlan || !family?.familyId) return;
    dispatch(clearShoppingListStatus());
    const result = await dispatch(requestShoppingList({
      planId: currentPlan.planId,
      familyId: family.familyId,
      shoppingListName: t("shoppingListAutoName", { date: weekStart }),
    }));
    if (requestShoppingList.fulfilled.match(result)) navigate(`/lists/${result.payload.shoppingListId}`);
  }

  function handleRetryLoad() {
    if (!family?.familyId) return;
    dispatch(fetchMealPlan({ familyId: family.familyId, weekStart }));
  }

  const handleUpdateSlot = useCallback(
    // eslint-disable-next-line react-hooks/preserve-manual-memoization -- manual memoisation pre-dates the React Compiler rule; owner: juangcarmona; review: 2027-03-31
    (slot: MealSlotDetail, content: SlotContent) => {
      if (!currentPlan || !family?.familyId) return;
      dispatch(
        updateMealSlot({
          planId: currentPlan.planId,
          familyId: family.familyId,
          weekStart: currentPlan.weekStart,
          dayOfWeek: slot.dayOfWeek,
          mealType: slot.mealType,
          ...content,
        }),
      );
    },
    [dispatch, currentPlan, family?.familyId],
  );

  function handleCreateRecipe(data: {
    name: string;
    description?: string;
    prepTimeMinutes?: number;
    cookTimeMinutes?: number;
    servings?: number;
  }) {
    if (!family?.familyId) return;
    setCreateRecipeError(null);
    dispatch(createRecipe({ familyId: family.familyId, ...data }))
      .unwrap()
      .then(() => {
        setShowCreateRecipe(false);
        dispatch(fetchFamilyRecipes(family.familyId));
      })
      .catch((err: unknown) => {
        setCreateRecipeError(
          typeof err === "string" ? err : t("createRecipeError"),
        );
      });
  }

  // ── Derived ────────────────────────────────────────────────────────────────

  const hasRecipeSlots =
    currentPlan?.slots.some((s) => s.mealSourceType === "Recipe") ?? false;

  const canCopyFromPrev = !currentPlan && planStatus === "success" && copyStatus !== "loading";
  const isCompleted = currentPlan?.status === "Completed";
  const canRequestShoppingList =
    !!currentPlan && hasRecipeSlots && shoppingListStatus !== "loading";

  const copyErrorMessage =
    copyError === "noPreviousPlan"
      ? t("copyErrorNoPreviousPlan")
      : copyError === "alreadyExisted"
        ? t("copyErrorAlreadyExisted")
        : copyError
          ? t("copyErrorGeneric")
          : null;

  const selectedSlotKey = selectedSlot ? slotKey(selectedSlot) : null;

  // The plan lists its slots day by day, so the same meal of the day before is one day of slots earlier
  const sameMeal = currentPlan?.slots.filter((s) => s.mealType === selectedSlot?.mealType) ?? [];
  const previousDaySlot = sameMeal[sameMeal.findIndex((s) => s.dayOfWeek === selectedSlot?.dayOfWeek) - 1] ?? null;

  const inspectorContent = selectedSlot ? (
    <SlotInspectorContent
      key={`${currentPlan?.status}:${JSON.stringify(selectedSlot)}`}
      previous={previousDaySlot}
      readOnly={isCompleted}
      slot={selectedSlot}
      recipes={recipes}
      recipesStatus={recipesStatus}
      updateSlotStatus={updateSlotStatus}
      onSave={(content) => handleUpdateSlot(selectedSlot, content)}
      onCreateRecipe={() => setShowCreateRecipe(true)}
    />
  ) : null;

  return (
    <div className="l-surface mp-surface">
      <PageHeader
        title={t("title")}
        actions={<MealSections />}
        nav={
          <WeekNavigator
            weekStart={weekStart}
            isCurrentWeek={weekStart === currentHouseholdWeekStart}
            onPrev={() => navigateWeek("prev")}
            onCurrent={() => navigate("/meal-planning")}
            onNext={() => navigateWeek("next")}
          />
        }
      />

      <div className="l-surface-body">
        <div className="l-surface-content">

          {/* ── Loading ── */}
          {planStatus === "loading" && (
            <p className="mp-loading">{t("loading")}</p>
          )}

          {/* ── Error (genuine load failure: network/auth only) ── */}
          {planStatus === "error" && (
            <div className="mp-load-error">
              <p className="mp-error">{planError ?? t("loadError")}</p>
              <button
                type="button"
                className="btn btn-sm btn-ghost"
                onClick={handleRetryLoad}
              >
                {t("retryLoad")}
              </button>
            </div>
          )}

          {/* ── No plan this week ── */}
          {planStatus === "success" && !currentPlan && (
            <div className="mp-empty-week">
              <div className="mp-empty-week-header">
                <p className="mp-empty-week-title">{t("emptyWeek")}</p>
              </div>

              <div className="mp-empty-week-actions">
                <button
                  type="button"
                  className="btn btn-sm btn-primary"
                  onClick={handleCreatePlan}
                  disabled={planStatus !== "success"}
                >
                  {t("startFromScratch")}
                </button>
                <button
                  type="button"
                  className="btn btn-sm btn-ghost"
                  onClick={handleCopyFromPreviousWeek}
                  disabled={!canCopyFromPrev}
                >
                  {copyStatus === "loading" ? t("loading") : t("copyFromPreviousWeek")}
                </button>
                <button
                  type="button"
                  className="btn btn-sm btn-ghost"
                  disabled
                  title={t("applyTemplateSoon")}
                >
                  {t("applyTemplate")}
                </button>
              </div>

              {/* Inline notices for action failures */}
              {copyErrorMessage && (
                <p className="mp-notice mp-notice--warn">{copyErrorMessage}</p>
              )}
              {createError && (
                <p className="mp-notice mp-notice--warn">{createError}</p>
              )}
            </div>
          )}

          {/* ── Plan exists ── */}
          {currentPlan && (
            <>
              {/* Compact notice for copy conflict (alreadyExisted) */}
              {copyErrorMessage && (
                <p className="mp-notice mp-notice--warn">{copyErrorMessage}</p>
              )}

              {/* Toolbar */}
              <div className="mp-plan-actions">
                <div className="mp-plan-actions-left">
                  <span className="mp-plan-status">
                    {t(`planStatus.${currentPlan.status}` as Parameters<typeof t>[0])}
                  </span>
                  {currentPlan.status === "Draft" && (
                    <button
                      type="button"
                      className="btn btn-sm btn-primary"
                      onClick={() => handleAdvancePlan("activate")}
                      disabled={lifecycleStatus === "loading"}
                    >
                      {t("activatePlan")}
                    </button>
                  )}
                  {currentPlan.status === "Active" && (
                    <button
                      type="button"
                      className="btn btn-sm btn-ghost"
                      onClick={() => setConfirmFinish(true)}
                      disabled={lifecycleStatus === "loading"}
                    >
                      {t("finishWeek")}
                    </button>
                  )}
                  {isCompleted && <span className="mp-form-hint">{t("completedHint")}</span>}
                </div>
                <div className="mp-plan-actions-right">
                  {currentPlan.shoppingListId && (
                    <Link className="mp-plan-action-done" to={`/lists/${currentPlan.shoppingListId}`}>
                      {t("openShoppingList")}
                    </Link>
                  )}
                  {!isCompleted && <button
                    type="button"
                    className="btn btn-sm btn-ghost"
                    onClick={() => void handleRequestShoppingList()}
                    disabled={!canRequestShoppingList}
                    title={!hasRecipeSlots ? t("shoppingListNeedsRecipes") : undefined}
                  >
                    {shoppingListStatus === "loading" ? t("loading")
                      : t(currentPlan.shoppingListId ? "requestNewShoppingList" : "requestShoppingList")}
                  </button>}
                </div>
              </div>

              {shoppingListStatus === "error" && (
                <p className="mp-notice mp-notice--warn">{t("shoppingListError")}</p>
              )}

              {lifecycleStatus === "error" && (
                <p className="mp-notice mp-notice--warn">{t("lifecycleError")}</p>
              )}

              <WeekGrid
                plan={currentPlan}
                selectedSlotKey={selectedSlotKey}
                onSlotClick={(slot) => {
                  setSelectedSlot((prev) =>
                    prev && slotKey(prev) === slotKey(slot) ? null : slot,
                  );
                }}
              />
            </>
          )}
        </div>

        {/* Desktop inspector */}
        {!isMobile && selectedSlot && (
          <InspectorPanel
            title={t(`mealTypes.${selectedSlot.mealType}` as Parameters<typeof t>[0])}
            onClose={() => setSelectedSlot(null)}
          >
            {inspectorContent}
          </InspectorPanel>
        )}
      </div>

      {/* Mobile bottom sheet */}
      {isMobile && (
        <BottomSheetDetail
          open={!!selectedSlot}
          title={
            selectedSlot
              ? t(`mealTypes.${selectedSlot.mealType}` as Parameters<typeof t>[0])
              : undefined
          }
          onClose={() => setSelectedSlot(null)}
        >
          {inspectorContent}
        </BottomSheetDetail>
      )}

      <ConfirmDialog
        isOpen={confirmFinish}
        title={t("finishWeek")}
        message={t("finishWeekConfirm")}
        confirmLabel={t("finishWeek")}
        cancelLabel={t("cancelSlot")}
        onConfirm={() => handleAdvancePlan("finish")}
        onCancel={() => setConfirmFinish(false)}
      />

      {/* Create recipe modal */}
      {showCreateRecipe && (
        <CreateRecipeModal
          onConfirm={handleCreateRecipe}
          onCancel={() => {
            setShowCreateRecipe(false);
            setCreateRecipeError(null);
          }}
          isSubmitting={createRecipeStatus === "loading"}
          error={createRecipeError}
        />
      )}
    </div>
  );
}
