import { useEffect, useState } from "react";
import { documentsApi } from "./documentsApi";

export function useDocumentsAvailable(familyId: string | undefined) {
  const [availableFamily, setAvailableFamily] = useState<string>();
  useEffect(() => {
    if (!familyId) return;
    const controller = new AbortController();
    documentsApi.status(familyId, controller.signal).then(result => {
      if (!controller.signal.aborted && result.available) setAvailableFamily(familyId);
    }).catch(() => undefined);
    return () => controller.abort();
  }, [familyId]);

  return familyId !== undefined && availableFamily === familyId;
}
