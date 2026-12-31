import { describe, expect, it } from "vitest";
import { isCurrentSurface } from "./navigation";

const chats = { to: "/chats", labelKey: "chats", sections: ["/agents"] };

describe("the current surface of the navigation", () => {
  it.each(["/chats", "/chats/personal/1", "/agents", "/agents/owl"])("marks Chats at %s", path => {
    expect(isCurrentSurface(path, chats)).toBe(true);
  });

  it.each(["/agenda", "/chatsworth", "/lists"])("does not mark Chats at %s", path => {
    expect(isCurrentSurface(path, chats)).toBe(false);
  });
});
