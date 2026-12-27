import { useState } from "react";
import { useTranslation } from "react-i18next";
import { FamilyMark } from "../../../components/FamilyMark";

const IMAGE_TYPES = ["image/png", "image/jpeg", "image/webp"];

export function FamilyIconField({ name, iconPng, canEdit, onChange, onPreparing }: {
  name: string;
  iconPng?: string | null;
  canEdit: boolean;
  onChange: (value: string) => void;
  onPreparing: (busy: boolean) => void;
}) {
  const { t } = useTranslation("settings");
  const [busy, setBusy] = useState(false);
  const [failed, setFailed] = useState(false);

  async function load(file: File) {
    setFailed(false);
    setBusy(true);
    onPreparing(true);
    try {
      onChange(await prepareIcon(file));
    } catch {
      setFailed(true);
    } finally {
      setBusy(false);
      onPreparing(false);
    }
  }

  return <div className="form-group">
    <label htmlFor={canEdit ? "household-icon" : undefined}>{t("familyIcon.label")}</label>
    <div className="family-icon-field">
      <FamilyMark name={name} iconPng={iconPng} size={48} />
      {canEdit && <>
        <input id="household-icon" type="file" accept={IMAGE_TYPES.join(",")} disabled={busy}
          aria-describedby="household-icon-hint" onChange={event => {
            const file = event.target.files?.[0];
            event.target.value = "";
            if (file) void load(file);
          }} />
        {iconPng && <button className="c-button c-button--ghost" disabled={busy} type="button"
          onClick={() => { setFailed(false); onChange(""); }}>{t("familyIcon.reset")}</button>}
      </>}
    </div>
    {canEdit && <p id="household-icon-hint">{t("familyIcon.hint")}</p>}
    {failed && <p className="error-msg" role="alert">{t("familyIcon.invalid")}</p>}
  </div>;
}

async function prepareIcon(file: File) {
  if (!IMAGE_TYPES.includes(file.type) || file.size > 8 * 1024 * 1024) throw new Error("Unsupported icon");
  const image = await createImageBitmap(file);
  try {
    const canvas = document.createElement("canvas");
    canvas.width = canvas.height = 128;
    const context = canvas.getContext("2d");
    if (!context) throw new Error("Canvas unavailable");
    const scale = 128 / Math.max(image.width, image.height);
    const width = image.width * scale;
    const height = image.height * scale;
    context.drawImage(image, (128 - width) / 2, (128 - height) / 2, width, height);
    return canvas.toDataURL("image/png").split(",")[1];
  } finally {
    image.close();
  }
}
