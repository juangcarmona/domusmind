let bffMode = import.meta.env.VITE_AUTH_MODE === "oidc-bff";
export const isBffMode = () => bffMode;
export async function loadAuthMode() {
  const response = await fetch("/api/session/mode", { credentials: "same-origin", cache: "no-store" });
  if (!response.ok) throw new Error("Sign-in configuration is unavailable");
  const body = await response.json() as { mode: string };
  if (!["oidc-bff", "local-jwt"].includes(body.mode)) throw new Error("Unknown sign-in configuration");
  bffMode = body.mode === "oidc-bff";
}
