import { useEffect, useState } from "react";
import { domusmindApi, type RoutineReminder, type RoutineReminderTime } from "../../api/domusmindApi";
import { validReminder } from "./routineReminder";

export function useRoutineReminderPreview(familyId: string, start: string, value: RoutineReminder | null) {
  const [response, setResponse] = useState<{ query: string; timing: RoutineReminderTime } | null>(null);
  const [failedQuery, setFailedQuery] = useState("");
  const valid = value && validReminder(value, start);
  const lead = value?.minutesBefore != null;
  const params = new URLSearchParams({ familyId, previousDay: String(!!value?.previousDay) });
  if (start) params.set("start", start);
  if (lead) params.set("minutesBefore", String(value.minutesBefore));
  if (value?.at) params.set("at", value.at);
  const query = valid ? params.toString() : "";
  const preview = response?.query === query ? response.timing : null;

  useEffect(() => {
    if (!query) return;
    const controller = new AbortController();
    domusmindApi.getRoutineReminderTime(new URLSearchParams(query), controller.signal)
      .then(result => {
        if (!controller.signal.aborted) {
          setResponse({ query, timing: result });
          setFailedQuery("");
        }
      })
      .catch(() => {
        if (!controller.signal.aborted) setFailedQuery(query);
      });
    return () => controller.abort();
  }, [query]);

  return { preview, failed: !!query && failedQuery === query };
}
