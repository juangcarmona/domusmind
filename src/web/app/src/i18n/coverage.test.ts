import { describe, expect, it } from "vitest";
import i18n, { SUPPORTED_LANG_CODES } from "./index";
import { maintenanceMessages } from "../features/agents/operator/maintenance/maintenanceMessages";

const catalogs = import.meta.glob<{ default: Record<string, unknown> }>("./locales/*/*.ts", { eager: true });
function strings(value: Record<string, unknown>, prefix = ""): Record<string, unknown> {
  return Object.fromEntries(Object.entries(value).flatMap(([key, child]) => {
    const path = prefix ? `${prefix}.${key}` : key;
    return child && typeof child === "object" ? Object.entries(strings(child as Record<string, unknown>, path)) : [[path, child]];
  }));
}
const namespaces = [...new Set(Object.keys(catalogs).filter(path => !path.endsWith("/telegram.ts")).map(path => path.split("/").at(-1)!))];
const resourceName = (file: string) => file.replace(/-([a-z])/g, (_, letter: string) => letter.toUpperCase());

describe("web translations", () => {
  for (const language of SUPPORTED_LANG_CODES) {
    for (const filename of namespaces) {
      const file = filename.replace(".ts", "");
      it(`${language}/${file} is registered and preserves every string and interpolation`, () => {
        const reference = Object.assign({}, ...SUPPORTED_LANG_CODES.map(code => strings(catalogs[`./locales/${code}/${filename}`]?.default ?? {})), strings(catalogs[`./locales/en/${filename}`]?.default ?? {}));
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

// RecipeFormModal accepts ASCII commas when splitting the tags field.
it.each(["ja", "zh"])("keeps the recipe tags example usable in %s", language => {
  const example = i18n.getFixedT(language, "common")("literal.recipeTagsExample");
  expect(example.split(",")).toHaveLength(3);
  expect(example).not.toMatch(/[、，]/);
});

it.each(SUPPORTED_LANG_CODES)("preserves the literal enrolment command in %s", language => {
  expect(maintenanceMessages(language).tokenHelp).toContain("domusmind-node enrol");
});
