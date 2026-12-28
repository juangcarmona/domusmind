import { describe, expect, it } from "vitest";
import { humanizeEntityId, isTechnicalEntity, matchesQuery, suggestedKind } from "./homeEntityPresentation";
import type { HomeEntity } from "./homesApi";

const entity = (entityId: string, room: string | null = null): HomeEntity => ({
  entityId, room, kind: null, classified: false, restricted: false, securityDevice: false,
  readable: false, readableWhenOpened: false, reason: null,
});

describe("home entity presentation", () => {
  it("turns an entity ID into a readable label", () => {
    expect(humanizeEntityId("light.living_room_ceiling")).toBe("Living room ceiling");
    expect(humanizeEntityId("sun.sun")).toBe("Sun");
    expect(humanizeEntityId("sensor.")).toBe("sensor.");
  });

  it("recognises installation entities and diagnostic readings", () => {
    for (const id of ["update.core_update", "button.sensor_identify", "sun.sun", "zone.home", "person.adult",
      "device_tracker.phone", "weather.forecast_home", "sensor.sun_next_dawn", "sensor.kitchen_humidity_battery", "sensor.kitchen_linkquality", "binary_sensor.window_battery_low"])
      expect(isTechnicalEntity(id), id).toBe(true);
    for (const id of ["light.kitchen", "sensor.kitchen_humidity", "lock.front_door", "camera.garden", "script.good_night"])
      expect(isTechnicalEntity(id), id).toBe(false);
  });

  it("suggests the entity domain as its type, with thermostat for climate", () => {
    expect(suggestedKind("light.kitchen")).toBe("light");
    expect(suggestedKind("climate.living_room")).toBe("thermostat");
  });

  it("matches by readable label, entity ID or room", () => {
    const lamp = entity("light.reading_lamp", "Study");
    expect(matchesQuery(lamp, "reading lamp")).toBe(true);
    expect(matchesQuery(lamp, "light.read")).toBe(true);
    expect(matchesQuery(lamp, "study")).toBe(true);
    expect(matchesQuery(lamp, "kitchen")).toBe(false);
    expect(matchesQuery(lamp, "  ")).toBe(true);
  });
});
