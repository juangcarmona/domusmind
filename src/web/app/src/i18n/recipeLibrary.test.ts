import { describe, expect, it } from "vitest";
import en from "./locales/en/recipe-library";
import de from "./locales/de/recipe-library";
import es from "./locales/es/recipe-library";
import fr from "./locales/fr/recipe-library";
import it_ from "./locales/it/recipe-library";
import ja from "./locales/ja/recipe-library";
import zh from "./locales/zh/recipe-library";

describe("the texts of Recipes", () => {
  it.each(Object.entries({ de, es, fr, it: it_, ja, zh }))("are complete in %s", (_, texts) => {
    expect(Object.keys(texts)).toEqual(Object.keys(en));
    const amounts = (all: object) => Object.values(all).map(text => String(text).includes("{{count}}"));
    expect(amounts(texts)).toEqual(amounts(en));
  });
});
