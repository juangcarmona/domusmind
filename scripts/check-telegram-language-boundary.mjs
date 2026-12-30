import { readFileSync, readdirSync } from 'node:fs';
import { join } from 'node:path';

const directories = [
  'src/backend/DomusMind.Application/Features/Chats/Telegram',
  'src/backend/DomusMind.Infrastructure/Integrations/Telegram',
];

export function telegramLanguageViolations(path, source) {
  // Telegram bot token and username formats are protocol identifiers.
  if (path.endsWith('/TelegramBotApi.cs')) {
    source = source.replace(/\[GeneratedRegex\("\^\[0-9\]\+:\[A-Za-z0-9_-\]\{20,128\}\$"\)\]\s+private static partial Regex TokenPattern\(\);/, '')
      .replace(/\[GeneratedRegex\("\^\[A-Za-z0-9_\]\{5,32\}\$"\)\]\s+private static partial Regex UsernamePattern\(\);/, '')
      .replace('using System.Text.RegularExpressions;', '');
  }
  const findings = [];
  if (/\b(?:Regex|GeneratedRegex|RegexOptions|RegularExpressions)\b/.test(source)) findings.push('regular expression');
  // Wire decoding in the receiver uses Telegram entities, literal slash commands and exact callback tokens.
  const protocol = new Set(['TelegramMentionFilter.cs', 'TelegramDirectCommand.cs', 'TelegramFamilyInteraction.cs',
    'TelegramPdfCaption.cs', 'TelegramHelp.cs']);
  if (!protocol.has(path.split('/').at(-1))
      && /\b(?:text|message|original|caption|utterance|normalized|question|prompt)\s*\.\s*(?:Contains|StartsWith|EndsWith|IndexOf|Split)\s*\(/i.test(source))
    findings.push('string matching on message text');
  return findings.map(finding => `${path}: ${finding}`);
}

export function checkTelegramLanguageBoundary() {
  return directories.flatMap(directory => readdirSync(directory, { recursive: true })
    .filter(name => name.endsWith('.cs'))
    .flatMap(name => {
      const file = join(directory, name);
      return telegramLanguageViolations(file, readFileSync(file, 'utf8'));
    }));
}
