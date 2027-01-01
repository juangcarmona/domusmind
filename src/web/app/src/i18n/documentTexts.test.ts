import { describe, expect, it } from "vitest";
import auth from "./locales/es/auth";
import agenda from "./locales/es/agenda";

describe("Spanish action labels", () => {
  it("announces saving a password", () => {
    expect(auth.saving).toBe("Guardando…");
  });
  it("opens the day view", () => {
    expect(agenda.day.drillIn).toBe("Abrir vista del día");
  });
  it("describes scheduled entries", () => {
    expect(agenda.day.summary.timed).toBe("{{count}} programado");
  });
});
