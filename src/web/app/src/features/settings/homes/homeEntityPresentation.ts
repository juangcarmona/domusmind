import type { HomeEntity } from "./homesApi";

/** Home Assistant domains that describe the installation itself rather than something a household uses. */
const technicalDomains = new Set([
  "update", "button", "sun", "zone", "weather", "person", "device_tracker", "number", "select", "event",
  "conversation", "tts", "stt", "wake_word", "assist_satellite", "input_boolean", "input_number",
  "input_select", "input_text", "input_datetime", "input_button",
]);

/** Diagnostic readings that Home Assistant integrations add next to the useful one. */
const technicalSuffix = /_(battery(_level|_low|_state)?|linkquality|link_quality|rssi|signal_strength|last_seen|firmware|identify|uptime)$/;

export const entityDomain = (entityId: string) => entityId.split(".", 1)[0];

/** A readable label from the entity ID, used until Home Assistant names are available. */
export function humanizeEntityId(entityId: string) {
  const objectId = entityId.slice(entityId.indexOf(".") + 1);
  const words = objectId.replace(/_+/g, " ").trim();
  return words ? words[0].toUpperCase() + words.slice(1) : entityId;
}

/** Readings the built-in sun integration adds as sensors. */
const sunSensor = /^sensor\.sun_/;

export function isTechnicalEntity(entityId: string) {
  return technicalDomains.has(entityDomain(entityId)) || technicalSuffix.test(entityId) || sunSensor.test(entityId);
}

/** The type DomusMind suggests for an unclassified entity; the same rule Gecko uses for its proposals. */
export function suggestedKind(entityId: string) {
  const domain = entityDomain(entityId);
  return domain === "climate" ? "thermostat" : domain;
}

export function matchesQuery(entity: HomeEntity, query: string) {
  const text = query.trim().toLocaleLowerCase();
  if (!text) return true;
  return [entity.entityId, humanizeEntityId(entity.entityId), entity.room ?? "", entity.kind ?? ""]
    .some(value => value.toLocaleLowerCase().includes(text));
}
