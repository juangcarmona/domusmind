import { useTranslation as useUiTranslation } from "react-i18next";
import { useState, useEffect } from "react";
import { useTranslation } from "react-i18next";
import type { IngredientDetail, RecipeDetail, RecipeSummary } from "../../../api/types/mealPlanningTypes";

const MEAL_TYPES = ["Breakfast", "MidMorningSnack", "Lunch", "AfternoonSnack", "Dinner"];

interface IngredientRow { name: string; quantity: string; unit: string }

interface RecipeFormModalProps {
  /** When editing an existing recipe, provide it here. Omit for creation. */
  initial?: RecipeSummary | RecipeDetail;
  isSubmitting: boolean;
  error: string | null;
  onSubmit: (data: RecipeFormData) => void;
  onCancel: () => void;
}

export interface RecipeFormData {
  name: string;
  description: string | null;
  prepTimeMinutes: number | null;
  cookTimeMinutes: number | null;
  servings: number | null;
  isFavorite: boolean;
  allowedMealTypes: string[];
  tags: string[];
  /** Only for a new recipe: afterwards each ingredient changes on its own. */
  ingredients: IngredientDetail[];
}

export function RecipeFormModal({
  initial,
  isSubmitting,
  error,
  onSubmit,
  onCancel,
}: RecipeFormModalProps) {
  const { t: uiText } = useUiTranslation("common");
  const { t } = useTranslation("recipeLibrary");
  const { t: tMeals } = useTranslation("mealPlanning");

  const [name, setName] = useState(initial?.name ?? "");
  const [description, setDescription] = useState(initial?.description ?? "");
  const [prepTime, setPrepTime] = useState(
    initial?.prepTimeMinutes != null ? String(initial.prepTimeMinutes) : "",
  );
  const [cookTime, setCookTime] = useState(
    initial?.cookTimeMinutes != null ? String(initial.cookTimeMinutes) : "",
  );
  const [servings, setServings] = useState(
    initial?.servings != null ? String(initial.servings) : "",
  );
  const [isFavorite, setIsFavorite] = useState(initial?.isFavorite ?? false);
  const [allowedMealTypes, setAllowedMealTypes] = useState<string[]>(
    initial?.allowedMealTypes ?? [],
  );
  const [tagsRaw, setTagsRaw] = useState((initial?.tags ?? []).join(", "));

  const [ingredients, setIngredients] = useState<IngredientRow[]>([]);

  // Reset form if `initial` changes (e.g., modal reused)
  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- state is synchronised from props or an API inside the effect; pre-dates the React Compiler rule; owner: juangcarmona; review: 2027-03-31
    setName(initial?.name ?? "");
    setDescription(initial?.description ?? "");
    setPrepTime(initial?.prepTimeMinutes != null ? String(initial.prepTimeMinutes) : "");
    setCookTime(initial?.cookTimeMinutes != null ? String(initial.cookTimeMinutes) : "");
    setServings(initial?.servings != null ? String(initial.servings) : "");
    setIsFavorite(initial?.isFavorite ?? false);
    setAllowedMealTypes(initial?.allowedMealTypes ?? []);
    setTagsRaw((initial?.tags ?? []).join(", "));
  }, [initial]);

  function changeIngredient(index: number, change: Partial<IngredientRow>) {
    setIngredients((rows) => rows.map((row, i) => (i === index ? { ...row, ...change } : row)));
  }

  function toggleMealType(mt: string) {
    setAllowedMealTypes((prev) =>
      prev.includes(mt) ? prev.filter((x) => x !== mt) : [...prev, mt],
    );
  }

  function handleSubmit(e: React.FormEvent) {
    e.preventDefault();
    const tags = tagsRaw
      .split(",")
      .map((t) => t.trim())
      .filter(Boolean);
    onSubmit({
      name: name.trim(),
      description: description.trim() || null,
      prepTimeMinutes: prepTime ? parseInt(prepTime, 10) : null,
      cookTimeMinutes: cookTime ? parseInt(cookTime, 10) : null,
      servings: servings ? parseInt(servings, 10) : null,
      isFavorite,
      allowedMealTypes,
      tags,
      ingredients: ingredients.filter((row) => row.name.trim()).map((row) => ({
        name: row.name.trim(),
        quantity: row.quantity ? parseFloat(row.quantity) : null,
        unit: row.unit.trim() || null,
      })),
    });
  }

  const isEditing = !!initial;

  return (
    <div className="mp-modal-backdrop" role="dialog" aria-modal="true">
      <div className="mp-modal">
        <div className="mp-modal-header">
          <h2 className="mp-modal-title">
            {isEditing ? t("editHeading") : t("createHeading")}
          </h2>
        </div>
        <form className="mp-modal-form" onSubmit={handleSubmit} noValidate>
          {/* Name */}
          <div className="mp-form-field">
            <label className="mp-form-label" htmlFor="rl-name">
              {t("nameLabel")}
            </label>
            <input
              id="rl-name"
              type="text"
              className="mp-form-input"
              placeholder={t("namePlaceholder")}
              value={name}
              onChange={(e) => setName(e.target.value)}
              required
              autoFocus
            />
          </div>

          {/* Description */}
          <div className="mp-form-field">
            <label className="mp-form-label" htmlFor="rl-description">
              {t("descriptionLabel")}
            </label>
            <input
              id="rl-description"
              type="text"
              className="mp-form-input"
              placeholder={t("descriptionPlaceholder")}
              value={description}
              onChange={(e) => setDescription(e.target.value)}
            />
          </div>

          {/* Times + Servings */}
          <div className="mp-form-row">
            <div className="mp-form-field">
              <label className="mp-form-label" htmlFor="rl-prep">
                {t("prepTimeLabel")}
              </label>
              <input
                id="rl-prep"
                type="number"
                className="mp-form-input mp-form-input--compact"
                min={0}
                value={prepTime}
                onChange={(e) => setPrepTime(e.target.value)}
              />
            </div>
            <div className="mp-form-field">
              <label className="mp-form-label" htmlFor="rl-cook">
                {t("cookTimeLabel")}
              </label>
              <input
                id="rl-cook"
                type="number"
                className="mp-form-input mp-form-input--compact"
                min={0}
                value={cookTime}
                onChange={(e) => setCookTime(e.target.value)}
              />
            </div>
            <div className="mp-form-field">
              <label className="mp-form-label" htmlFor="rl-servings">
                {t("servingsLabel")}
              </label>
              <input
                id="rl-servings"
                type="number"
                className="mp-form-input mp-form-input--compact"
                min={1}
                value={servings}
                onChange={(e) => setServings(e.target.value)}
              />
            </div>
          </div>

          {/* Allowed meal types */}
          <div className="mp-form-field">
            <span className="mp-form-label">{t("allowedMealTypesLabel")}</span>
            <div className="mp-source-picker" style={{ marginTop: "var(--space-1)" }}>
              {MEAL_TYPES.map((mt) => (
                <button
                  key={mt}
                  type="button"
                  className={[
                    "mp-source-picker-btn",
                    allowedMealTypes.includes(mt) ? "is-active" : "",
                  ]
                    .filter(Boolean)
                    .join(" ")}
                  onClick={() => toggleMealType(mt)}
                >
                  {tMeals(`mealTypes.${mt}` as Parameters<typeof tMeals>[0])}
                </button>
              ))}
            </div>
          </div>

          {/* Tags */}
          <div className="mp-form-field">
            <label className="mp-form-label" htmlFor="rl-tags">
              {t("tagsLabel")}
            </label>
            <input
              id="rl-tags"
              type="text"
              className="mp-form-input"
              placeholder={uiText("literal.recipeTagsExample")}
              value={tagsRaw}
              onChange={(e) => setTagsRaw(e.target.value)}
            />
          </div>

          {!isEditing && (
            <div className="mp-form-field">
              <span className="mp-form-label">{t("ingredients")}</span>
              {ingredients.map((row, index) => (
                <div key={index} className="rl-ingredient-form-row">
                  <input
                    type="text"
                    className="rl-ingredient-form-input"
                    aria-label={t("ingredientName")}
                    placeholder={t("ingredientName")}
                    value={row.name}
                    onChange={(e) => changeIngredient(index, { name: e.target.value })}
                    autoFocus
                  />
                  <input
                    type="number"
                    className="rl-ingredient-form-input"
                    aria-label={t("ingredientQuantity")}
                    placeholder={t("ingredientQuantity")}
                    value={row.quantity}
                    onChange={(e) => changeIngredient(index, { quantity: e.target.value })}
                    min={0}
                    step="any"
                  />
                  <input
                    type="text"
                    className="rl-ingredient-form-input"
                    aria-label={t("ingredientUnit")}
                    placeholder={t("ingredientUnit")}
                    value={row.unit}
                    onChange={(e) => changeIngredient(index, { unit: e.target.value })}
                  />
                </div>
              ))}
              <button
                type="button"
                className="btn btn-xs btn-ghost"
                onClick={() => setIngredients((rows) => [...rows, { name: "", quantity: "", unit: "" }])}
              >
                + {t("addIngredient")}
              </button>
            </div>
          )}

          {/* Favourite */}
          <div className="mp-form-field mp-form-field--inline">
            <label className="mp-form-label" htmlFor="rl-favorite">
              {t("isFavoriteLabel")}
            </label>
            <input
              id="rl-favorite"
              type="checkbox"
              checked={isFavorite}
              onChange={(e) => setIsFavorite(e.target.checked)}
            />
          </div>

          {error && <p className="mp-form-error">{error}</p>}

          <div className="mp-modal-actions">
            <button
              type="button"
              className="btn btn-sm btn-ghost"
              onClick={onCancel}
              disabled={isSubmitting}
            >
              {t("cancelForm")}
            </button>
            <button
              type="submit"
              className="btn btn-sm btn-primary"
              disabled={isSubmitting || !name.trim()}
            >
              {t("saveRecipe")}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
