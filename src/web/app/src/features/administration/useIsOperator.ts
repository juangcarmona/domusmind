import { useEffect, useState } from "react";
import { useAuth } from "../../auth/AuthProvider";
import { operatorHomesApi } from "../settings/homes/operatorHomesApi";

const known = new Map<string, boolean>();

/** Whether the server lets this account operate the installation. Undefined until it answers. */
export function useIsOperator(): boolean | undefined {
  const userId = useAuth().user?.userId;
  const [answer, setAnswer] = useState<{ userId: string; operator: boolean }>();

  useEffect(() => {
    if (!userId || known.has(userId)) return;
    const controller = new AbortController();
    const settle = (operator: boolean) => {
      if (!controller.signal.aborted) setAnswer({ userId, operator });
    };
    void operatorHomesApi.list(controller.signal).then(() => {
      known.set(userId, true);
      settle(true);
    }).catch((error: { status?: number }) => {
      if (error.status === 403) known.set(userId, false);
      settle(false);
    });
    return () => controller.abort();
  }, [userId]);

  if (!userId) return false;
  return known.get(userId) ?? (answer?.userId === userId ? answer.operator : undefined);
}
