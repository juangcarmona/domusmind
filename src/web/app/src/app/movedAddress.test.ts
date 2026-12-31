import { describe, expect, it } from "vitest";
import { movedAddress } from "./movedAddress";

describe("addresses from before the surfaces moved", () => {
  it.each([
    ["/settings", "", "/account"],
    ["/settings", "?tab=profile", "/account"],
    ["/settings", "?tab=household", "/family-settings?tab=household"],
    ["/settings/", "?tab=telegram", "/family-settings?tab=telegram"],
    ["/settings", "?tab=homes", "/administration/connections"],
    ["/settings", "?tab=agents", "/administration/automations"],
    ["/settings", "?tab=about", "/about"],
    ["/agents/operator/maintenance", "", "/administration/machines"],
    ["/agents/automations", "", "/administration/automations"],
    ["/chats/operator/suricata", "?request=1", "/administration/machines/suricata?request=1"],
    ["/chats/operator/suricata/preparation", "?request=1", "/administration/machines/suricata/preparation?request=1"],
  ])("%s%s leads to %s", (path, search, target) => {
    expect(movedAddress(path, search)).toBe(target);
  });

  it.each(["/agenda", "/agents/owl", "/settings/oauth/outlook/callback"])("%s stays", path => {
    expect(movedAddress(path, "")).toBeUndefined();
  });
});
