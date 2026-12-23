import { useCallback, useEffect, useRef, useState } from "react";
import { telegramApi } from "./telegramApi";
import type { Snapshot } from "./types";

// Uses the existing Settings API/local-state pattern. No alternate auth or cache is introduced.
export function useTelegramSettings(familyId: string) {
  const [snapshot, setSnapshot] = useState<Snapshot>();
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [success, setSuccess] = useState<"saved" | "sharedAgenda.zoneSaved" | null>(null);
  const generation = useRef(0);
  const operationPending = useRef(false);
  const refresh = useCallback(async () => {
    const requestId = ++generation.current;
    try {
      const [integration, reads, publications, setup, sharedAgenda] = await Promise.all([
        telegramApi.status(familyId), telegramApi.reads(familyId), telegramApi.jobs(familyId), telegramApi.setup(familyId), telegramApi.sharedAgenda(familyId),
      ]);
      if (requestId === generation.current) { setSnapshot({ familyId, integration, reads, publications, setup, sharedAgenda }); setError(""); }
    } catch (reason) {
      if (requestId === generation.current) setError(typeof reason === "object" && reason && "code" in reason && typeof reason.code === "string" ? reason.code : "request_failed");
    }
  }, [familyId]);
  const invalidate = useCallback(() => { generation.current++; }, []);
  useEffect(() => {
    void Promise.resolve().then(refresh);
    return invalidate;
  }, [refresh, invalidate]);
  const data = snapshot?.familyId === familyId ? snapshot : undefined;
  const polling = data?.integration.ownChallenge ? 5_000 : 30_000;
  useEffect(() => {
    const timer = window.setInterval(() => { if (!busy) void refresh(); }, polling);
    return () => window.clearInterval(timer);
  }, [refresh, polling, busy]);
  async function run<T>(operation: () => Promise<T>, successMessage: "saved" | "sharedAgenda.zoneSaved" = "saved"): Promise<T | undefined> {
    if (operationPending.current) return;
    operationPending.current = true;
    setBusy(true); setError(""); setSuccess(null);
    try { const result = await operation(); setSuccess(successMessage); await refresh(); return result; }
    catch (reason) {
      await refresh();
      setError(typeof reason === "object" && reason && "code" in reason && typeof reason.code === "string" ? reason.code : "request_failed");
    }
    finally { operationPending.current = false; setBusy(false); }
  }
  return { data, busy, error, success, refresh, run };
}
