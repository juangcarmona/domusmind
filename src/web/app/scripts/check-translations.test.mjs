import { mkdtempSync, mkdirSync, writeFileSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { afterEach, describe, expect, it } from 'vitest';
import { checkTranslations, supportedLanguages } from './check-translations.mjs';

let root;
afterEach(() => { if (root) rmSync(root, { recursive: true, force: true }); });
function fixture(catalogs) {
  root = mkdtempSync(join(tmpdir(), 'web-translations-'));
  for (const [language, namespaces] of Object.entries(catalogs)) {
    mkdirSync(join(root, language));
    for (const [namespace, strings] of Object.entries(namespaces)) {
      writeFileSync(join(root, language, `${namespace}.ts`), `export default ${JSON.stringify(strings)} as const;`);
    }
  }
  return root;
}

describe('translation check regressions', () => {
  it('detects untranslated calendar connection text', () => {
    expect(checkTranslations(fixture({ en: { settings: { connectedCalendars: { disconnect: 'Disconnect' } } }, es: { settings: { connectedCalendars: { disconnect: 'Disconnect' } } } }), ['en', 'es']))
      .toEqual(['es/settings:connectedCalendars.disconnect: identical to English']);
  });
  it('detects an English key missing from a translated namespace', () => {
    expect(checkTranslations(fixture({ en: { lists: {} }, es: { lists: { createChecklistName: 'Nombre' } } }), ['en', 'es']))
      .toEqual(['en/lists:createChecklistName']);
  });
  it('detects a namespace absent from English altogether', () => {
    expect(checkTranslations(fixture({ en: {}, es: { lists: { title: 'Listas' } } }), ['en', 'es']))
      .toEqual(['en/lists:title']);
  });
  it('detects an entirely absent supported language directory', () => {
    expect(checkTranslations(fixture({ en: { common: { title: 'Title' } } }), ['en', 'es']))
      .toEqual(['es/common:title']);
  });
  it('reports empty strings and changed interpolation by language and key', () => {
    expect(checkTranslations(fixture({ en: { common: { title: 'Title', count: '{{count}} items' } }, es: { common: { title: ' ', count: '{{number}} elementos' } } }), ['en', 'es']))
      .toEqual(['es/common:title', 'es/common:count: interpolation mismatch']);
  });
  it('accepts reordered interpolation and keeps Telegram excluded', () => {
    expect(checkTranslations(fixture({ en: { common: { title: '{{first}} {{last}}' }, telegram: { title: 'Telegram' } }, es: { common: { title: '{{last}} {{first}}' } } }), ['en', 'es']))
      .toEqual([]);
  });
  it('reads supported languages from the application rather than directory discovery', () => {
    fixture({});
    const path = join(root, 'index.ts');
    writeFileSync(path, 'export const SUPPORTED_LANG_CODES = ["en", "es"] as const;');
    expect(supportedLanguages(path)).toEqual(['en', 'es']);
  });
});
