import type { Run } from "./maintenanceApi";

export function maintenanceMessages(language?: string) {
  const es = language?.startsWith("es") ?? false;
  const say = (spanish: string, english: string) => es ? spanish : english;
  return {
    title: say("Mantenimiento", "Maintenance"),
    scope: say("Las recetas que mantienen tus máquinas. Ves qué harían, las apruebas una vez y se repiten solas.",
      "The recipes that maintain your machines. You see what they would do, approve them once, and they repeat."),
    loading: say("Cargando las máquinas…", "Loading the machines…"),
    unavailable: say("Esta página es solo para quien administra la instalación.", "This page is only for the operator of the installation."),
    failed: say("No se ha podido hacer. Vuelve a intentarlo.", "It could not be done. Try again."),
    busy: say("Ya hay una en marcha. Espera a que termine.", "One is already running. Wait until it ends."),
    planNeeded: say("La lista ya no vale. Pide otra antes de aprobar.", "The list is no longer valid. Ask for a new one before you approve."),
    agents: say("Agentes", "Agents"),
    none: say("Todavía no hay ninguna máquina.", "There are no machines yet."),
    add: say("Añadir una máquina", "Add a machine"),
    machineName: say("Nombre de la máquina", "Name of the machine"),
    register: say("Añadir", "Add"),
    token: say("Crear código de alta", "Create enrolment code"),
    tokenHelp: say("Úsalo en la máquina con domusmind-node enrol. Sirve una vez y no se vuelve a mostrar.", "Use it on the machine with domusmind-node enrol. It works once and is not shown again."),
    seen: (at: string) => say(`Última señal: ${at}`, `Last seen: ${at}`),
    never: say("Aún no se ha conectado.", "It has not connected yet."),
    disabled: say("Desactivada", "Switched off"),
    allow: say("Permitir mantenimiento", "Allow maintenance"),
    allowHelp: say("Podrá decir qué recetas tiene y qué harían, y ejecutar las que apruebes.", "It will be able to say which recipes it has and what they would do, and run the ones you approve."),
    refresh: say("Buscar recetas", "Look for recipes"),
    asking: say("Preguntando a la máquina…", "Asking the machine…"),
    noRecipes: say("La máquina no tiene recetas instaladas.", "The machine has no recipes installed."),
    version: (version: string) => say(`Versión ${version}`, `Version ${version}`),
    limit: (count: number) => say(`${count} cambios como máximo por vez`, `${count} changes at most each time`),
    notAllowed: say("La máquina todavía no la admite: falta en su política.", "The machine does not accept it yet: its policy does not have it."),
    waits: say("Espera tu aprobación", "Waits for your approval"),
    see: say("Ver qué haría", "See what it would do"),
    approved: say("Aprobada", "Approved"),
    stopped: say("Parada con todos los agentes", "Stopped with all the agents"),
    start: say("Volver a activar", "Start again"),
    daily: (time: string, next: string) => say(`Cada día a las ${time}. Próxima: ${next}`, `Every day at ${time}. Next: ${next}`),
    byHand: say("Solo cuando tú la ejecutas.", "Only when you run it."),
    changedFiles: say("Sus archivos han cambiado. No se ejecutará.", "Its files changed. It will not run."),
    runNow: say("Ejecutar ahora", "Run now"),
    withdraw: say("Retirar la aprobación", "Withdraw the approval"),
    records: say("Registro de los últimos 90 días", "Record of the last 90 days"),
    noRecords: say("Aún no se ha ejecutado ninguna.", "None has run yet."),
    details: say("Ver la lista", "See the list"),
    close: say("Cerrar", "Close"),
    wouldChange: (count: number) => say(`Cambiaría ${count}`, `It would change ${count}`),
    changed: (count: number) => say(`Cambiado: ${count}`, `Changed: ${count}`),
    kept: (count: number) => say(`Se conserva: ${count}`, `Kept: ${count}`),
    failedItems: (count: number) => say(`Ha fallado: ${count}`, `Failed: ${count}`),
    approveTitle: say("Aprobar esta receta", "Approve this recipe"),
    approveHelp: say("Vale para esta versión, en esta máquina. No volverá a preguntarte en cada ejecución.", "It covers this version on this machine. It will not ask you again on each run."),
    everyDay: say("Ejecutarla cada día", "Run it every day"),
    hour: say("Hora", "Time"),
    approve: say("Aprobar", "Approve"),
    overLimit: say("Hoy hay más cambios que su límite, así que no haría nada.", "Today there are more changes than its limit, so it would do nothing."),
    outcome(run: Run) {
      if (!run.completedAt) return say("En marcha…", "Running…");
      if (run.outcome === "Succeeded") return !run.applies ? this.wouldChange(run.changed)
        : run.changed === 0 ? say("No había nada que hacer", "There was nothing to do") : this.changed(run.changed);
      if (run.outcome === "Refused") return say("La máquina no la aceptó", "The machine did not accept it");
      if (run.outcome === "Unknown") return say("No se sabe cómo terminó", "The outcome is not known");
      if (run.outcome === "Missed") return say("No se ejecutó", "It did not run");
      if (run.reason === "over_limit") return say("Superaba su límite: no cambió nada", "Over its limit: nothing changed");
      return run.failed > 0 ? this.failedItems(run.failed) : say("Falló antes de cambiar nada", "It failed before it changed anything");
    },
  };
}
export type MaintenanceMessages = ReturnType<typeof maintenanceMessages>;
