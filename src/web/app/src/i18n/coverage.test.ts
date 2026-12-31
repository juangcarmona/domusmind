import { describe, expect, it } from "vitest";
import i18n, { SUPPORTED_LANG_CODES } from "./index";

const catalogs = import.meta.glob<{ default: Record<string, unknown> }>("./locales/*/*.ts", { eager: true });
function strings(value: Record<string, unknown>, prefix = ""): Record<string, unknown> {
  return Object.fromEntries(Object.entries(value).flatMap(([key, child]) => {
    const path = prefix ? `${prefix}.${key}` : key;
    return child && typeof child === "object" ? Object.entries(strings(child as Record<string, unknown>, path)) : [[path, child]];
  }));
}
const namespaces = Object.keys(catalogs).filter(path => path.startsWith("./locales/en/") && !path.endsWith("/telegram.ts"));
const resourceName = (file: string) => file.replace(/-([a-z])/g, (_, letter: string) => letter.toUpperCase());

describe("web translations", () => {
  for (const language of SUPPORTED_LANG_CODES) {
    for (const path of namespaces) {
      const file = path.split("/").at(-1)!.replace(".ts", "");
      it(`${language}/${file} is registered and preserves every string and interpolation`, () => {
        const reference = strings(catalogs[path].default);
        const actual = strings(i18n.getResourceBundle(language, resourceName(file)) ?? {});
        for (const [key, value] of Object.entries(reference)) {
          expect(actual[key], `${language}/${file}:${key}`).toBeTypeOf("string");
          expect(String(actual[key]).trim(), `${language}/${file}:${key}`).not.toBe("");
          const variables = (text: unknown) => String(text).match(/{{.*?}}/g)?.sort() ?? [];
          expect(variables(actual[key]), `${language}/${file}:${key} interpolation`).toEqual(variables(value));
        }
      });
    }
  }
});

it("reports resource bundles without silently falling back to English", () => {
  expect(i18n.getResourceBundle("missing-language", "common")).toBeUndefined();
  expect(i18n.getFixedT("de", "common")("literal.colorNumber", { number: 7 })).toContain("7");
});
