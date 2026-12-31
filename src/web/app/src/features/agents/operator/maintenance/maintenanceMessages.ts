import translationCatalog from "../../../../i18n";
import type { Run } from "./maintenanceApi";

export function maintenanceMessages(language?: string) {
  return {
    title: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator23"),
    scope: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator24"),
    loading: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator25"),
    unavailable: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator26"),
    failed: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator27"),
    busy: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator28"),
    planNeeded: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator29"),
    none: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator30"),
    add: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator31"),
    machineName: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator32"),
    register: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator33"),
    token: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator34"),
    tokenHelp: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator35"),
    seen: (at: string) => translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator36", { value0: at }),
    never: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator37"),
    disabled: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator38"),
    allow: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator39"),
    allowHelp: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator40"),
    refresh: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator41"),
    asking: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator42"),
    noRecipes: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator43"),
    version: (version: string) => translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator44", { value0: version }),
    limit: (count: number) => translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator45", { value0: count }),
    notAllowed: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator46"),
    waits: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator47"),
    see: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator48"),
    approved: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator49"),
    stopped: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator50"),
    start: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator51"),
    daily: (time: string, next: string) => translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator52", { value0: time, value1: next }),
    byHand: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator53"),
    changedFiles: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator54"),
    runNow: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator55"),
    withdraw: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator56"),
    records: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator57"),
    noRecords: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator58"),
    details: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator59"),
    close: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator60"),
    wouldChange: (count: number) => translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator61", { value0: count }),
    changed: (count: number) => translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator62", { value0: count }),
    kept: (count: number) => translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator63", { value0: count }),
    failedItems: (count: number) => translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator64", { value0: count }),
    approveTitle: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator65"),
    approveHelp: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator66"),
    everyDay: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator67"),
    hour: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator68"),
    approve: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator69"),
    overLimit: translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator70"),
    outcome(run: Run) {
      if (!run.completedAt) return translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator71");
      if (run.outcome === "Succeeded") return !run.applies ? this.wouldChange(run.changed)
        : run.changed === 0 ? translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator72") : this.changed(run.changed);
      if (run.outcome === "Refused") return translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator73");
      if (run.outcome === "Unknown") return translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator74");
      if (run.outcome === "Missed") return translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator75");
      if (run.reason === "over_limit") return translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator76");
      return run.failed > 0 ? this.failedItems(run.failed) : translationCatalog.getFixedT(language ?? translationCatalog.language, "common")("embedded.operator77");
    },
  };
}
export type MaintenanceMessages = ReturnType<typeof maintenanceMessages>;
