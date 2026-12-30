import { useEffect, useState } from "react";
import { useTranslation } from "react-i18next";
import { modelsApi, type ModelInUse } from "../../../api/modelsApi";

export function ModelsInUseSection({ familyId }: { familyId: string }) {
  const { t } = useTranslation("settings");
  const [models, setModels] = useState<ModelInUse[]>();
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    let current = true;
    void modelsApi.inUse(familyId).then(value => { if (current) setModels(value); })
      .catch(() => { if (current) setFailed(true); });
    return () => { current = false; };
  }, [familyId]);

  return (
    <section className="settings-section" aria-labelledby="models-in-use-title">
      <h2 id="models-in-use-title">{t("models.title")}</h2>
      <p>{t("models.help")}</p>
      {failed && <p role="alert">{t("models.failed")}</p>}
      {models?.length === 0 && <p>{t("models.none")}</p>}
      {!!models?.length && (
        <ul>
          {models.map(item => (
            <li key={`${item.name}-${item.model}`}>{item.model} · {t(item.isLocal ? "models.local" : "models.hosted")}</li>
          ))}
        </ul>
      )}
    </section>
  );
}
