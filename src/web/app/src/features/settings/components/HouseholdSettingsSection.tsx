import { useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { useAppDispatch, useAppSelector } from "../../../store/hooks";
import { updateHouseholdSettings } from "../../../store/householdSlice";
import { setUiLanguage } from "../../../store/uiSlice";

import { FIRST_DAY_OPTIONS, DATE_FORMAT_OPTIONS } from "../types";
import { ModelsInUseSection } from "./ModelsInUseSection";
import { FamilyIconField } from "./FamilyIconField";
import { FamilyStorageSection } from "./FamilyStorageSection";

export function HouseholdSettingsSection() {
  const { t } = useTranslation("settings");
  const { t: tCommon } = useTranslation("common");
  const dispatch = useAppDispatch();
  const family = useAppSelector((s) => s.household.family);
  const canEdit = useAppSelector((s) => s.household.members.some((m) => m.isCurrentUser && m.isManager));
  const allLanguages = useAppSelector((s) => s.languages.items);

  const [name, setName] = useState(family?.name ?? "");
  const [iconPng, setIconPng] = useState<string>();
  const [preparingIcon, setPreparingIcon] = useState(false);
  const [languageCode, setLanguageCode] = useState(family?.primaryLanguageCode ?? "");
  const [firstDayOfWeek, setFirstDayOfWeek] = useState(family?.firstDayOfWeek ?? "");
  const [timeZoneId, setTimeZoneId] = useState(family?.timeZoneId ?? "");
  const [quietStart, setQuietStart] = useState(family?.quietHoursStart ?? "22:00");
  const [quietEnd, setQuietEnd] = useState(family?.quietHoursEnd ?? "08:00");
  const [dateFormat, setDateFormat] = useState(family?.dateFormatPreference ?? "");

  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  if (!family) return null;

  async function handleSave(e: FormEvent) {
    e.preventDefault();
    if (!family || !canEdit || preparingIcon || saving) return;
    setError(null);
    setSuccess(null);
    setSaving(true);

    const result = await dispatch(
      updateHouseholdSettings({
        familyId: family.familyId,
        name: name.trim(),
        primaryLanguageCode: languageCode || null,
        firstDayOfWeek: firstDayOfWeek || null,
        dateFormatPreference: dateFormat || null,
        timeZoneId: timeZoneId || null,
        quietHoursStart: quietStart,
        quietHoursEnd: quietEnd,
        iconPng,
      }),
    );

    setSaving(false);

    if (updateHouseholdSettings.fulfilled.match(result)) {
      setIconPng(undefined);
      setSuccess(t("household.saved"));
      // Language is now applied automatically via uiSlice extraReducers
      // reacting to updateHouseholdSettings.fulfilled.
    } else {
      setError((result.payload as string) ?? tCommon("failed"));
    }
  }

  return (
    <>
      <section className="settings-section">
        <h2 className="settings-section-title">{t("household.title")}</h2>
        <form onSubmit={handleSave} className="settings-form">
          <fieldset disabled={!canEdit || saving} style={{ border: 0, padding: 0, margin: 0, minWidth: 0 }}>
          <div className="form-group">
            <label htmlFor="household-name">{t("household.name")}</label>
            <input
              id="household-name"
              type="text"
              className="form-control"
              value={name}
              onChange={(e) => setName(e.target.value)}
              required
              maxLength={100}
            />
          </div>

          <FamilyIconField name={name} iconPng={iconPng ?? family.iconPng}
            canEdit={canEdit} onChange={setIconPng} onPreparing={setPreparingIcon} />

          <div className="form-group">
            <label htmlFor="household-lang">{t("household.language")}</label>
            <select
              id="household-lang"
              className="form-control"
              value={languageCode}
              onChange={(e) => {
                setLanguageCode(e.target.value);
                if (e.target.value) dispatch(setUiLanguage(e.target.value));
              }}
            >
              <option value="">—</option>
              {allLanguages.map((l) => (
                <option key={l.code} value={l.code}>
                  {l.nativeDisplayName} ({l.code})
                </option>
              ))}
            </select>
          </div>

          <div className="form-group">
            <label htmlFor="first-day">{t("household.firstDayOfWeek")}</label>
            <select
              id="first-day"
              className="form-control"
              value={firstDayOfWeek}
              onChange={(e) => setFirstDayOfWeek(e.target.value)}
            >
              <option value="">—</option>
              {FIRST_DAY_OPTIONS.map((d) => (
                <option key={d} value={d}>
                  {t(`household.days.${d}` as never)}
                </option>
              ))}
            </select>
          </div>

          <div className="form-group">
            <label htmlFor="date-format">{t("household.dateFormat")}</label>
            <select
              id="date-format"
              className="form-control"
              value={dateFormat}
              onChange={(e) => setDateFormat(e.target.value)}
            >
              <option value="">—</option>
              {DATE_FORMAT_OPTIONS.map((f) => (
                <option key={f} value={f}>
                  {f}
                </option>
              ))}
            </select>
          </div>

          <div className="form-group">
            <label htmlFor="household-timezone">{t("household.timeZone")}</label>
            <input id="household-timezone" className="form-control" type="text"
              value={timeZoneId} onChange={(e) => setTimeZoneId(e.target.value)}
              maxLength={100} required={Boolean(family.timeZoneId)} placeholder="Europe/Madrid" aria-describedby="household-timezone-help" />
            <p id="household-timezone-help">{t("household.timeZoneHelp")}</p>
          </div>

          <fieldset className="form-group household-quiet-hours" aria-describedby="household-quiet-help">
            <legend>{t("household.quietHours")}</legend>
            <label>{t("household.quietFrom")} <input className="form-control" type="time" required value={quietStart} onChange={(e) => setQuietStart(e.target.value)} /></label>
            <label>{t("household.quietTo")} <input className="form-control" type="time" required value={quietEnd} onChange={(e) => setQuietEnd(e.target.value)} /></label>
            <p id="household-quiet-help">{t("household.quietHelp")}</p>
          </fieldset>

          {error && <p className="error-msg">{error}</p>}
          {success && <p className="success-msg">{success}</p>}

          <button type="submit" className="btn" disabled={saving || preparingIcon || !name.trim()}>
            {saving ? t("household.saving") : t("household.save")}
          </button>
          </fieldset>
        </form>
      </section>
      {canEdit && <FamilyStorageSection familyId={family.familyId} />}
      <ModelsInUseSection key={family.familyId} familyId={family.familyId} />
    </>
  );
}
