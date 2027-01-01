import { readFileSync, readdirSync } from 'node:fs';
import { resolve } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import vm from 'node:vm';
import ts from 'typescript';

function files(directory) {
  try { return readdirSync(directory).filter(name => name.endsWith('.ts')); }
  catch (error) {
    if (error.code === 'ENOENT') return [];
    throw error;
  }
}
function load(path) {
  try {
    const source = readFileSync(path, 'utf8');
    return vm.runInNewContext(source.replace('export default', '(').replace(/\s+as const;?\s*$/, ')'));
  } catch (error) {
    if (error.code === 'ENOENT') return {};
    throw error;
  }
}
function flatten(value, prefix = '', result = {}) {
  for (const [key, child] of Object.entries(value)) {
    const path = prefix ? `${prefix}.${key}` : key;
    if (typeof child === 'object' && child !== null) flatten(child, path, result);
    else result[path] = child;
  }
  return result;
}
const variables = text => JSON.stringify(text.match(/{{.*?}}/g)?.sort() ?? []);

export function checkTranslations(root, languages) {
  // Telegram is maintained separately from this web-only change (#647).
  const namespaces = [...new Set(languages.flatMap(language => files(`${root}/${language}`)))].filter(name => name !== 'telegram.ts');
  const problems = [];
  for (const namespace of namespaces) {
    const catalogs = Object.fromEntries(languages.map(language => [language, flatten(load(`${root}/${language}/${namespace}`))]));
    const keys = new Set(Object.values(catalogs).flatMap(catalog => Object.keys(catalog)));
    for (const key of keys) {
      const reference = catalogs.en?.[key] ?? Object.values(catalogs).find(catalog => typeof catalog[key] === 'string')?.[key];
      for (const language of languages) {
        const text = catalogs[language][key];
        const location = `${language}/${namespace.replace('.ts', '')}:${key}`;
        if (typeof text !== 'string' || !text.trim()) problems.push(location);
        else if (typeof reference === 'string' && variables(text) !== variables(reference)) problems.push(`${location}: interpolation mismatch`);
      }
    }
  }
  return problems;
}

export function supportedLanguages(indexPath) {
  const source = ts.createSourceFile(indexPath, readFileSync(indexPath, 'utf8'), ts.ScriptTarget.Latest, true);
  for (const statement of source.statements) {
    if (!ts.isVariableStatement(statement)) continue;
    for (const declaration of statement.declarationList.declarations) {
      if (declaration.name.getText(source) !== 'SUPPORTED_LANG_CODES') continue;
      const initializer = declaration.initializer;
      const array = ts.isAsExpression(initializer) ? initializer.expression : initializer;
      if (ts.isArrayLiteralExpression(array) && array.elements.every(ts.isStringLiteral)) return array.elements.map(element => element.text);
    }
  }
  throw new Error('SUPPORTED_LANG_CODES must be an explicit array of language codes.');
}

if (process.argv[1] && import.meta.url === pathToFileURL(resolve(process.argv[1])).href) {
  const root = fileURLToPath(new URL('../src/i18n/locales/', import.meta.url));
  const languages = supportedLanguages(fileURLToPath(new URL('../src/i18n/index.ts', import.meta.url)));
  const problems = checkTranslations(root, languages);
  problems.forEach(problem => console.error(problem));
  console.log(`${problems.length} translation problems (Telegram excluded).`);
  process.exitCode = problems.length ? 1 : 0;
}
