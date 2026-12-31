import i18n from "../../../i18n";
import type common from "../../../i18n/locales/en/common";

type Messages = typeof common.embedded.personalChat;

export function personalAgentChatMessages(language?: string): Messages {
  return i18n.getFixedT(language ?? i18n.language, "common")("embedded.personalChat", { returnObjects: true }) as Messages;
}
