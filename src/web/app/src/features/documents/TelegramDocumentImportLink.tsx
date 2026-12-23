import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { telegramDocumentImportsApi } from "./telegramDocumentImportsApi";

export function TelegramDocumentImportLink({ familyId }: { familyId: string }) {
  const { t } = useTranslation("documents");
  const [availableFamily, setAvailableFamily] = useState<string>();
  useEffect(() => {
    const controller = new AbortController();
    telegramDocumentImportsApi.activity(familyId, controller.signal).then(result => {
      if (!controller.signal.aborted && result.available) setAvailableFamily(familyId);
    }).catch(() => undefined);
    return () => controller.abort();
  }, [familyId]);

  return availableFamily === familyId
    ? <Link className="btn btn-ghost" to="/documents/telegram-imports">{t("telegramImport.heading")}</Link>
    : null;
}
