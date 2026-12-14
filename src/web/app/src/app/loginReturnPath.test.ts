import { describe, expect, it } from "vitest";
import { loginReturnPath } from "./loginReturnPath";
describe("authenticated capture and settings return paths", () => {
  it("preserves the fixed Inbox and Telegram settings destinations", () => {
    expect(loginReturnPath("/inbox", "")).toBe("/inbox");
    expect(loginReturnPath("/settings", "?tab=telegram")).toBe("/settings?tab=telegram");
  });
  it("cannot use a supplied external or arbitrary path as a redirect", () => {
    for (const path of ["//evil.invalid", "https://evil.invalid", "/settings/../../other", "/other"])
      expect(loginReturnPath(path, "?returnTo=https://evil.invalid")).toBe("/");
  });
});
