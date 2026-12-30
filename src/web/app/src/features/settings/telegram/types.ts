export interface Mutation { id: string; state: string; reason?: string }
export interface Pairing { id: string; botId: string; botUsername: string; chatId: string; chatTitle: string; state: string; reason: string | null; generation: number }
export interface Binding { id: string; personId: string; telegramUserId: string; isOwn: boolean }
export interface Challenge { id: string; expiresAtUtc: string; observedTelegramUserId: string | null }
export interface IssuedChallenge { challengeId: string; instruction: string; expiresAtUtc: string }
export interface DocumentAnswerSettings { available: boolean; enabled: boolean; revision: number; disclosureRevision: number; familyPdfIntakeApproved: boolean }
export interface Integration {
  enabled: boolean; canManage: boolean; pairing: Pairing | null; bindings: Binding[];
  ownChallenge: Challenge | null; documentAnswers?: DocumentAnswerSettings | null;
}
export interface Setup {
  botUsername: string | null; suggestedChatId: string | null; suggestedChatTitle: string | null;
  receiverConnected: boolean; botAdministrator: boolean | null; problem: string | null;
}
export interface ModelInUse { name: string; hosting: string; model: string }
export interface Assistance { allowed: boolean; reason: string | null; timeZone: string | null; disclosureRevision: string; models: ModelInUse[] }
export interface AssistanceRequest { pairingId: string; pairingGeneration: number; disclosureRevision: string; allow: boolean }
export interface DailySummary {
  grantRevision: number | null; jobRevision: number | null; atLocal: string | null; publishing: boolean;
  nextAtUtc: string | null; lastState: string | null; lastReason: string | null;
}
export interface DailySummaryRequest {
  pairingId: string; pairingGeneration: number; expectedGrantRevision: number | null; expectedJobRevision: number | null;
  disclosureRevision: string; expectedTimeZone: string; consentToSharedAgenda: false; publish: boolean; atLocal: string;
}
export interface Snapshot { familyId: string; integration: Integration; setup: Setup; assistance: Assistance; daily: DailySummary }
export type Run = <T>(operation: () => Promise<T>) => Promise<T | undefined>;
