import { readFileSync, readdirSync } from 'node:fs';
import { dirname, basename, relative, resolve } from 'node:path';
import { execFileSync } from 'node:child_process';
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
function load(path, read = path => readFileSync(path, 'utf8')) {
  try {
    const source = read(path);
    if (source === undefined) return {};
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
// Provider names are intentionally language-neutral.
const identicalCalendarValues = new Set([
  'gmail.title',
]);
const variables = text => JSON.stringify(text.match(/{{.*?}}/g)?.sort() ?? []);

export function checkTranslations(root, languages, storage = {}) {
  const list = storage.files ?? files;
  // Telegram is maintained separately from this web-only change (#647).
  const namespaces = [...new Set(languages.flatMap(language => list(`${root}/${language}`)))].filter(name => name !== 'telegram.ts');
  const problems = [];
  for (const namespace of namespaces) {
    const catalogs = Object.fromEntries(languages.map(language => [language, flatten(load(`${root}/${language}/${namespace}`, storage.read))]));
    const keys = new Set(Object.values(catalogs).flatMap(catalog => Object.keys(catalog)));
    for (const key of keys) {
      const reference = catalogs.en?.[key] ?? Object.values(catalogs).find(catalog => typeof catalog[key] === 'string')?.[key];
      for (const language of languages) {
        const text = catalogs[language][key];
        const location = `${language}/${namespace.replace('.ts', '')}:${key}`;
        if (typeof text !== 'string' || !text.trim()) problems.push(location);
        else if (typeof reference === 'string' && variables(text) !== variables(reference)) problems.push(`${location}: interpolation mismatch`);
        else if (language !== 'en' && namespace === 'settings.ts' &&
          (key.startsWith('connectedCalendars.') || key.startsWith('gmail.')) &&
          text === reference && !identicalCalendarValues.has(key)) problems.push(`${location}: identical to English`);
      }
    }
  }
  return problems;
}

export function supportedLanguages(indexPath, read = path => readFileSync(path, 'utf8')) {
  const source = ts.createSourceFile(indexPath, read(indexPath), ts.ScriptTarget.Latest, true);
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

export function stagedStorage() {
  const repository = execFileSync('git', ['rev-parse', '--show-toplevel'], { encoding: 'utf8' }).trim();
  const index = execFileSync('git', ['ls-files', '--stage', '-z', '--', 'src/web/app/src/i18n'], { cwd: repository, encoding: 'utf8' });
  const entries = new Map(index.split('\0').filter(Boolean).map(entry => {
    const [metadata, name] = entry.split('\t');
    const [, oid, stage] = metadata.split(' ');
    if (stage !== '0') throw new Error(`Resolve the staged conflict in ${name} before checking translations.`);
    return [name, oid];
  }));
  // Read all staged blobs in one Git process instead of spawning one per catalog.
  const oids = [...new Set(entries.values())];
  const output = execFileSync('git', ['cat-file', '--batch'], { cwd: repository, input: oids.join('\n') + '\n', maxBuffer: 8 * 1024 * 1024 });
  const contents = new Map();
  let offset = 0;
  for (const oid of oids) {
    const newline = output.indexOf(10, offset);
    const [actualOid, type, size] = output.subarray(offset, newline).toString('utf8').split(' ');
    if (actualOid !== oid || type !== 'blob') throw new Error(`Cannot read staged translation blob ${oid}.`);
    const end = newline + 1 + Number(size);
    contents.set(oid, output.subarray(newline + 1, end).toString('utf8'));
    offset = end + 1;
  }
  return {
    files: directory => [...entries.keys()].filter(path => dirname(path) === relative(repository, directory)).map(path => basename(path)),
    read: path => contents.get(entries.get(relative(repository, path))),
  };
}

if (process.argv[1] && import.meta.url === pathToFileURL(resolve(process.argv[1])).href) {
  const root = fileURLToPath(new URL('../src/i18n/locales/', import.meta.url));
  const storage = process.argv.includes('--staged') ? stagedStorage() : {};
  const languages = supportedLanguages(fileURLToPath(new URL('../src/i18n/index.ts', import.meta.url)), storage.read);
  const problems = checkTranslations(root, languages, storage);
  problems.forEach(problem => console.error(problem));
  console.log(`${problems.length} translation problems (Telegram excluded).`);
  process.exitCode = problems.length ? 1 : 0;
}
