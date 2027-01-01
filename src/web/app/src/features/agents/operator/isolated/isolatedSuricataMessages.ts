import translationCatalog from "../../../../i18n";
export function isolatedSuricataMessages(language?: string) {
  const operatorText = translationCatalog.getFixedT(language ?? translationCatalog.language, "common");
  return {
    title: operatorText("embedded.operator78"),
    readOnly: operatorText("embedded.operator79"),
    scope: operatorText("embedded.operator80"),
    node: operatorText("embedded.operator81"),
    loading: operatorText("embedded.operator82"),
    unavailable: operatorText("embedded.operator83"),
    reload: operatorText("embedded.operator84"),
    question: operatorText("embedded.operator85"),
    run: operatorText("embedded.operator86"),
    retry: operatorText("embedded.operator87"),
    unconfirmed: operatorText("embedded.operator88"),
    stop: operatorText("embedded.operator89"),
    stopping: operatorText("embedded.operator90"),
    stopFailed: operatorText("embedded.operator91"),
    stopped: operatorText("embedded.operator92"),
    unknown: operatorText("embedded.operator93"),
    unconfirmedStop: operatorText("embedded.operator94"),
    facts: operatorText("embedded.operator95"),
    interpretation: operatorText("embedded.operator96"),
    progress: operatorText("embedded.operator97"),
    status: (value: string) => (({
      queued: operatorText("embedded.operator98"), claimed: operatorText("embedded.operator99"), completed: operatorText("embedded.operator100"),
      failed: operatorText("embedded.operator101"), expired: operatorText("embedded.operator102"),
      Starting: operatorText("embedded.operator103"), Running: operatorText("embedded.operator104"),
      Succeeded: operatorText("embedded.operator105"), Failed: operatorText("embedded.operator106"),
      Refused: operatorText("embedded.operator107"), Cancelled: operatorText("embedded.operator108"),
      Stopping: operatorText("embedded.operator109"), Unknown: operatorText("embedded.operator110"),
    } as Record<string, string>)[value] ?? (operatorText("embedded.operator111"))),
  };
}
