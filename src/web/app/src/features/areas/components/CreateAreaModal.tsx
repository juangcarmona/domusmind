import { useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { useAppDispatch, useAppSelector } from "../../../store/hooks";
import { createArea } from "../../../store/areasSlice";
import { AREA_PALETTE } from "../utils/areaColors";

interface CreateAreaModalProps {
  familyId: string;
  onClose: () => void;
}

export function CreateAreaModal({ familyId, onClose }: CreateAreaModalProps) {
  const { t } = useTranslation("areas");
  const { t: tCommon } = useTranslation("common");
  const dispatch = useAppDispatch();

  const [name, setName] = useState("");
  const [color, setColor] = useState(AREA_PALETTE[0]);
  const people = useAppSelector((s) => s.household.members).filter((member) => member.role !== "Pet");
  const [ownerId, setOwnerId] = useState("");
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const isCustomColor = !AREA_PALETTE.includes(color);

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    if (!name.trim()) return;
    setSubmitting(true);
    setError(null);
    const owner = people.find((member) => member.memberId === ownerId);
    const result = await dispatch(createArea({
      familyId, name: name.trim(), color, owner: owner ? { memberId: owner.memberId, name: owner.preferredName || owner.name } : null,
    }));
    setSubmitting(false);
    if (createArea.fulfilled.match(result)) {
      onClose();
    } else {
      setError((result.payload as string) ?? t("createError"));
    }
  }

  return (
    <div className="modal-backdrop" onClick={onClose}>
      <div className="modal" onClick={(e) => e.stopPropagation()}>
        <h2>{t("createHeading")}</h2>
        <form onSubmit={handleSubmit}>
          <div className="form-group">
            <label htmlFor="area-name-input">{t("nameLabel")}</label>
            <input
              id="area-name-input"
              className="form-control"
              type="text"
              value={name}
              onChange={(e) => setName(e.target.value)}
              required
              autoFocus
              placeholder={t("namePlaceholder")}
            />
            <span className="form-hint">{t("createHint")}</span>
          </div>
          <div className="form-group">
            <label>{t("colorLabel")}</label>
            <div className="area-color-picker">
              {AREA_PALETTE.map((c) => (
                <button
                  key={c}
                  type="button"
                  className={`area-color-swatch${color === c ? " area-color-swatch--active" : ""}`}
                  style={{ background: c }}
                  onClick={() => setColor(c)}
                  aria-label={c}
                />
              ))}
              <div
                className={`area-color-custom-trigger${isCustomColor ? " area-color-custom-trigger--active" : ""}`}
                style={isCustomColor ? { background: color } : undefined}
                title={t("customColor")}
              >
                {!isCustomColor && <span className="area-color-custom-label" aria-hidden="true">+</span>}
                <input
                  type="color"
                  value={color}
                  onChange={(e) => setColor(e.target.value)}
                  aria-label={t("customColor")}
                />
              </div>
            </div>
          </div>
          <div className="form-group">
            <label htmlFor="area-owner-input">{t("ownerOptionalLabel")}</label>
            <select id="area-owner-input" className="form-control" value={ownerId} onChange={(e) => setOwnerId(e.target.value)}>
              <option value="">{t("noOwner")}</option>
              {people.map((member) => (
                <option key={member.memberId} value={member.memberId}>{member.preferredName || member.name}</option>
              ))}
            </select>
          </div>
          {error && <p className="error-msg">{error}</p>}
          <div className="modal-footer">
            <button type="button" className="btn btn-ghost" onClick={onClose}>
              {tCommon("cancel")}
            </button>
            <button
              type="submit"
              className="btn"
              disabled={submitting || !name.trim()}
            >
              {submitting ? tCommon("creating") : tCommon("create")}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
