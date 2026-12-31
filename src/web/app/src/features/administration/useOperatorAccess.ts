import { useEffect, useState } from "react";
import { useAuth } from "../../auth/AuthProvider";
import { maintenanceApi } from "../agents/operator/maintenance/maintenanceApi";
import { operatorHomesApi } from "../settings/homes/operatorHomesApi";

/** The server keeps two lists: who operates the machines, and who operates the rest of the installation. */
export type OperatorAccess = { installation: boolean; machines: boolean };

const none: OperatorAccess = { installation: false, machines: false };
const known = new Map<string, OperatorAccess>();

/** What the server lets this account operate. Undefined until it answers. */
export function useOperatorAccess(): OperatorAccess | undefined {
  const userId = useAuth().user?.userId;
  const [answer, setAnswer] = useState<{ userId: string; access: OperatorAccess }>();

  useEffect(() => {
    if (!userId || known.has(userId)) return;
    const controller = new AbortController();
    let certain = true;
    const allowed = (call: Promise<unknown>) => call.then(() => true, (error: { status?: number }) => {
      if (error.status !== 403) certain = false;
      return false;
    });
    void Promise.all([allowed(operatorHomesApi.list(controller.signal)), allowed(maintenanceApi.machines(controller.signal))])
      .then(([installation, machines]) => {
        if (controller.signal.aborted) return;
        const access = { installation, machines };
        if (certain) known.set(userId, access);
        setAnswer({ userId, access });
      });
    return () => controller.abort();
  }, [userId]);

  if (!userId) return none;
  return known.get(userId) ?? (answer?.userId === userId ? answer.access : undefined);
}
