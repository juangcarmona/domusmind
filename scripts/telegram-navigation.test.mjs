import { readFileSync } from 'node:fs';
import { test } from 'node:test';
import assert from 'node:assert/strict';

const read = path => readFileSync(new URL('../' + path, import.meta.url), 'utf8');
const infrastructure = 'src/backend/DomusMind.Infrastructure/Integrations/Telegram/';
const application = 'src/backend/DomusMind.Application/Features/Chats/Telegram/';

test('summary notices point to family Telegram settings', () => {
  const source = read(infrastructure + 'TelegramSummaryNotices.cs');
  assert.match(source, /Ajustes de la familia → Telegram/);
  assert.match(source, /Family settings → Telegram/);
});

test('home access and PDF help point to their web locations', () => {
  assert.match(read(infrastructure + 'TelegramHomeAnswers.cs'), /Casas → la casa → Gestionar casa/);
  assert.match(read(application + 'TelegramHelp.cs'), /Ajustes de la familia → Telegram/);
});
