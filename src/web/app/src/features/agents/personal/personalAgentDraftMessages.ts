import i18n from "../../../i18n";
import type common from "../../../i18n/locales/en/common";

type Messages = typeof common.embedded.personalDraft;

export function personalAgentDraftMessages(language?: string): Messages {
  return i18n.getFixedT(language ?? i18n.language, "common")("embedded.personalDraft", { returnObjects: true }) as Messages;
}
