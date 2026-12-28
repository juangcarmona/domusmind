import { describe, expect, it } from "vitest";
import { loginReturnPath, sessionLoginUrl } from "./loginReturnPath";

const id = "dbec8032-1c1d-40fb-89e2-510c960f22ab";

describe("authenticated return paths", () => {
  it.each([
    [`/documents/${id}`, "?revision=1&page=1", "#original"],
    [`/assets/${id}`, "", ""],
    [`/lists/${id}`, "", ""],
    ["/agenda", "?date=2026-12-21", ""],
    ["/inbox", "", ""],
    ["/settings", "?tab=telegram", ""],
  ])("returns to %s with its query and fragment in both auth modes", (path, query, hash) => {
    const returnPath = loginReturnPath(path, query, hash);
    expect(returnPath).toBe(path + query + hash);
    const challenge = new URL(sessionLoginUrl(returnPath), "https://domusmind.example");
    expect(challenge.pathname).toBe("/api/session/login");
    expect(challenge.searchParams.get("returnUrl")).toBe(path + query + hash);
    expect(challenge.hash).toBe("");
  });

  it.each(["//example.invalid", "https://example.invalid", "/settings/../other", "/other",
    "/settings/oauth/outlook/callback", "/documents/not-a-document", "/settings\n"])(
    "falls back from %s", (path) => {
      expect(loginReturnPath(path, "?tab=telegram", "#account")).toBe("/");
    },
  );

  it("only accepts query and fragment as URL components", () => {
    expect(loginReturnPath("/settings", "/other")).toBe("/");
    expect(loginReturnPath("/settings", "", "/other")).toBe("/");
  });
});
