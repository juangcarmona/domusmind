import translationCatalog from "../../../../i18n";
export function isolatedSuricataMessages(language?: string) {
  return {
    title: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator78"),
    readOnly: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator79"),
    scope: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator80"),
    node: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator81"),
    loading: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator82"),
    unavailable: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator83"),
    reload: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator84"),
    question: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator85"),
    run: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator86"),
    retry: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator87"),
    unconfirmed: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator88"),
    stop: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator89"),
    stopping: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator90"),
    stopFailed: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator91"),
    stopped: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator92"),
    unknown: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator93"),
    unconfirmedStop: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator94"),
    facts: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator95"),
    interpretation: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator96"),
    progress: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator97"),
    status: (value: string) => (({
      queued: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator98"), claimed: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator99"), completed: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator100"),
      failed: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator101"), expired: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator102"),
      Starting: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator103"), Running: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator104"),
      Succeeded: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator105"), Failed: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator106"),
      Refused: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator107"), Cancelled: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator108"),
      Stopping: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator109"), Unknown: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator110"),
    } as Record<string, string>)[value] ?? (translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator111"))),
  };
}
