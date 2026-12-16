import { isBffMode } from "../auth/authMode";
import { getStoredToken } from "../lib/tokenStorage";

export { getStoredToken };

const BASE_URL = "";

let csrfToken: string | null = null;

export async function getCsrfToken(pendingIdentity = false): Promise<string> {
  if (!pendingIdentity && csrfToken) return csrfToken;
  const response = await fetch(pendingIdentity ? "/api/access/csrf" : "/api/session/csrf", { credentials: "same-origin" });
  if (!response.ok) throw { status: response.status, message: "Session is unavailable" } as ApiError;
  const body = await response.json() as { token: string };
  if (!pendingIdentity) csrfToken = body.token;
  return body.token;
}

export interface ApiError {
  status: number;
  message: string;
  code?: string;
}

export async function request<T>(
  path: string,
  options?: RequestInit,
  token?: string | null,
): Promise<T> {
  const resolvedToken = isBffMode() ? null : token ?? getStoredToken();
  const method = options?.method?.toUpperCase() ?? "GET";
  const csrf = isBffMode() && !["GET", "HEAD", "OPTIONS"].includes(method)
    ? await getCsrfToken(path === "/api/access/accept")
    : null;
  const headers: HeadersInit = {
    "Content-Type": "application/json",
    ...(resolvedToken ? { Authorization: `Bearer ${resolvedToken}` } : {}),
    ...(csrf ? { "X-CSRF-TOKEN": csrf } : {}),
    ...options?.headers,
  };
  const res = await fetch(`${BASE_URL}${path}`, { ...options, headers, credentials: "same-origin" });
  if (!res.ok) {
    if (res.status === 401) csrfToken = null;
    let message = res.statusText;
    let code: string | undefined;
    try {
      const body = await res.json();
      if (body?.error) message = body.error;
      if (typeof body?.code === "string") code = body.code;
    } catch {
      // ignore
    }
    throw { status: res.status, message, ...(code ? { code } : {}) } as ApiError;
  }
  if (res.status === 204) return undefined as T;
  return res.json() as Promise<T>;
}
