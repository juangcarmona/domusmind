import translationCatalog from "../../../../i18n";
import type { Run } from "./maintenanceApi";

export function maintenanceMessages(language?: string) {
  const operatorText = translationCatalog.getFixedT(language ?? translationCatalog.language, "common");
  return {
    title: operatorText("embedded.operator23"),
    scope: operatorText("embedded.operator24"),
    loading: operatorText("embedded.operator25"),
    unavailable: operatorText("embedded.operator26"),
    failed: operatorText("embedded.operator27"),
    busy: operatorText("embedded.operator28"),
    planNeeded: operatorText("embedded.operator29"),
    none: operatorText("embedded.operator30"),
    add: operatorText("embedded.operator31"),
    machineName: operatorText("embedded.operator32"),
    register: operatorText("embedded.operator33"),
    token: operatorText("embedded.operator34"),
    tokenHelp: operatorText("embedded.operator35", { command: "domusmind-node enrol" }),
    seen: (at: string) => operatorText("embedded.operator36", { value0: at }),
    never: operatorText("embedded.operator37"),
    disabled: operatorText("embedded.operator38"),
    allow: operatorText("embedded.operator39"),
    allowHelp: operatorText("embedded.operator40"),
    refresh: operatorText("embedded.operator41"),
    asking: operatorText("embedded.operator42"),
    noRecipes: operatorText("embedded.operator43"),
    version: (version: string) => operatorText("embedded.operator44", { value0: version }),
    limit: (count: number) => operatorText("embedded.operator45", { value0: count }),
    notAllowed: operatorText("embedded.operator46"),
    waits: operatorText("embedded.operator47"),
    see: operatorText("embedded.operator48"),
    approved: operatorText("embedded.operator49"),
    stopped: operatorText("embedded.operator50"),
    start: operatorText("embedded.operator51"),
    daily: (time: string, next: string) => operatorText("embedded.operator52", { value0: time, value1: next }),
    byHand: operatorText("embedded.operator53"),
    changedFiles: operatorText("embedded.operator54"),
    runNow: operatorText("embedded.operator55"),
    withdraw: operatorText("embedded.operator56"),
    records: operatorText("embedded.operator57"),
    noRecords: operatorText("embedded.operator58"),
    details: operatorText("embedded.operator59"),
    close: operatorText("embedded.operator60"),
    wouldChange: (count: number) => operatorText("embedded.operator61", { value0: count }),
    changed: (count: number) => operatorText("embedded.operator62", { value0: count }),
    kept: (count: number) => operatorText("embedded.operator63", { value0: count }),
    failedItems: (count: number) => operatorText("embedded.operator64", { value0: count }),
    approveTitle: operatorText("embedded.operator65"),
    approveHelp: operatorText("embedded.operator66"),
    everyDay: operatorText("embedded.operator67"),
    hour: operatorText("embedded.operator68"),
    approve: operatorText("embedded.operator69"),
    overLimit: operatorText("embedded.operator70"),
    outcome(run: Run) {
      if (!run.completedAt) return operatorText("embedded.operator71");
      if (run.outcome === "Succeeded") return !run.applies ? this.wouldChange(run.changed)
        : run.changed === 0 ? operatorText("embedded.operator72") : this.changed(run.changed);
      if (run.outcome === "Refused") return operatorText("embedded.operator73");
      if (run.outcome === "Unknown") return operatorText("embedded.operator74");
      if (run.outcome === "Missed") return operatorText("embedded.operator75");
      if (run.reason === "over_limit") return operatorText("embedded.operator76");
      return run.failed > 0 ? this.failedItems(run.failed) : operatorText("embedded.operator77");
    },
  };
}
export type MaintenanceMessages = ReturnType<typeof maintenanceMessages>;
