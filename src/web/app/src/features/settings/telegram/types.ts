export interface Mutation { id: string; state: string; reason?: string }
export interface Pairing { id: string; botId: string; botUsername: string; chatId: string; chatTitle: string; state: string; reason: string | null; generation: number }
export interface Binding { id: string; personId: string; telegramUserId: string; isOwn: boolean }
export interface Challenge { id: string; expiresAtUtc: string; observedTelegramUserId: string | null }
export interface IssuedChallenge { challengeId: string; instruction: string; expiresAtUtc: string }
export interface ShoppingActionSettings { available: boolean; enabled: boolean; revision: number }
export interface DocumentAnswerSettings { available: boolean; enabled: boolean; revision: number; disclosureRevision: number; familyPdfIntakeApproved: boolean }
export interface Integration { enabled: boolean; canManage: boolean; pairing: Pairing | null; bindings: Binding[]; ownChallenge: Challenge | null; shoppingAction?: ShoppingActionSettings | null; documentAnswers?: DocumentAnswerSettings | null }
export type Capability = "Agenda" | "Tasks" | "Lists" | "Areas";
export interface ResourceOption { id: string; label: string; capabilities: Capability[] }
export interface Setup { botUsername: string | null; suggestedChatId: string | null; receiverConnected: boolean; botAdministrator: boolean | null; problem: string | null; resources: ResourceOption[]; resourcesTruncated: boolean }
export interface Disclosures { revision: string; explanation: string; providers: { id: string; name: string; hosting: string; model: string }[]; inboxCaptureUrl: string | null; herdDisclosureRevision?: string | null }
export interface ReadGrant { id: string; capabilities: Capability[]; allSharedResources: boolean; resourceIds: string[]; readTimeZone: string; allowInference: boolean; expiresAtUtc: string; isCurrent: boolean; reason: string | null; allowsHerd?: boolean }
export interface ReadSettings { canManage: boolean; disclosures: Disclosures; grant: ReadGrant | null }
export interface Scope { allSharedResources: boolean; resourceIds: string[] }
export interface GrantRequest extends Scope { capabilities: Capability[]; readTimeZone: string; expiryDays: number; allowInference: boolean; disclosureRevision: string; acknowledgeExternalProcessing: boolean; herdDisclosureRevision?: string | null }
export interface JobRequest extends Scope { name: string; grantId: string; timeZone: string; atLocal: string; quietStart: string; quietEnd: string; expectedRevision: number }
export interface Job extends Omit<JobRequest, "expectedRevision"> { id: string; producer: string; state: string; reason: string | null; revision: number; nextAtUtc: string | null; lastState: string | null; lastReason: string | null; lastAtUtc: string | null; isSharedAgendaSchedule: boolean }
export interface Publications { canManage: boolean; jobs: Job[] }
export interface LegacyAgendaPublication {
  id: string;
  revision: number;
  name: string;
  atLocal: string;
  timeZone: string;
  nextAtUtc: string | null;
}

export interface SharedAgendaSettings {
  timeZone: string | null;
  grantId: string | null;
  grantRevision: number | null;
  consentCurrent: boolean;
  consentReason: string | null;
  jobId: string | null;
  jobRevision: number | null;
  atLocal: string | null;
  publishing: boolean;
  nextAtUtc: string | null;
  lastState: string | null;
  lastReason: string | null;
  existingPublicationName: string | null;
  legacyPublication?: LegacyAgendaPublication | null;
  legacyTransitionBlock?: string | null;
  assistantAllowed: boolean;
}
export interface AllowAssistantRequest {
  grantId: string;
  expectedGrantRevision: number;
  disclosureRevision: string;
  allow: boolean;
}
export interface SharedAgendaRequest {
  pairingId: string;
  pairingGeneration: number;
  expectedGrantRevision: number | null;
  expectedJobRevision: number | null;
  disclosureRevision: string;
  expectedTimeZone: string;
  consentToSharedAgenda: boolean;
  publish: boolean;
  atLocal: string;
}
export interface ReplaceAgendaPublicationRequest extends Omit<SharedAgendaRequest, "publish"> {
  legacyJobId: string;
  expectedLegacyRevision: number;
  expectedGrantId: string | null;
  expectedJobId: string | null;
  confirmReplacement: boolean;
}

export interface Snapshot { familyId: string; integration: Integration; reads: ReadSettings; publications: Publications; setup: Setup; sharedAgenda: SharedAgendaSettings }
export type Run = <T>(operation: () => Promise<T>, successMessage?: "sharedAgenda.zoneSaved") => Promise<T | undefined>;
