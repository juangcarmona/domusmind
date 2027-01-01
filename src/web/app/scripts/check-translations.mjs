import { readFileSync, readdirSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import vm from 'node:vm';

const root = fileURLToPath(new URL('../src/i18n/locales/', import.meta.url));
// Telegram is maintained separately from this web-only change (#647).
const namespaces = readdirSync(`${root}/en`).filter(name => name.endsWith('.ts') && name !== 'telegram.ts');
const languages = readdirSync(root).sort();
function load(language, namespace) {
  try {
    const source = readFileSync(`${root}/${language}/${namespace}`, 'utf8');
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
let missing = 0;
for (const language of languages) {
  for (const namespace of namespaces) {
    const reference = flatten(load('en', namespace));
    const translated = flatten(load(language, namespace));
    for (const key of Object.keys(reference)) {
      if (typeof translated[key] !== 'string' || !translated[key].trim()) {
        console.error(`${language}/${namespace.replace('.ts', '')}:${key}`);
        missing++;
      } else if (JSON.stringify(translated[key].match(/{{.*?}}/g)?.sort() ?? []) !== JSON.stringify(reference[key].match(/{{.*?}}/g)?.sort() ?? [])) {
        console.error(`${language}/${namespace}:${key}: interpolation mismatch`);
        missing++;
      }
    }
  }
}
console.log(`${missing} missing translations (Telegram excluded).`);
process.exitCode = missing ? 1 : 0;
