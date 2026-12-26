export default {
  ask: "Consultar a los agentes",
  requestDescription: "Envía una consulta individual a los agentes de tu hogar.",
  question: "Tu consulta",
  send: "Enviar",
  sending: "Enviando…",
  cancel: "Cancelar consulta",
  refresh: "Actualizar estado",
  answer: "Respuesta",
  contributors: "Agentes que participaron",
  connectionLost: "No se pudo actualizar el estado de la consulta.",
  actionFailed: "No se pudo completar la operación. Vuelve a intentarlo.",
  status: {
    queued: "Consulta en cola",
    claimed: "Los agentes están trabajando",
    completed: "Consulta completada",
    failed: "Los agentes no pudieron completar la consulta",
    expired: "La consulta ha caducado",
    cancelled: "Consulta cancelada",
  },
  contribution: { pending: "Pendiente", completed: "Completada", failed: "Fallida", cancelled: "Cancelada" },
  "operations": "Operaciones de agentes",
  "operatorsOnly": "Tu cuenta necesita permiso de operador para consultar las ejecuciones.",
  "operationLoadFailed": "No se pudieron cargar las operaciones.",
  "loadingOperations": "Cargando operaciones…",
  "noTriggers": "Todavía no hay automatizaciones de agentes.",
  "trigger": "Automatización",
  "chooseTrigger": "Selecciona una automatización",
  "runs": "Ejecuciones",
  "noRuns": "Todavía no hay ejecuciones.",
  "retry": "Reintentar",
  "confirmRetry": "Confirmar reintento",
  "retryFailed": "No se pudo reintentar la ejecución. Actualiza el estado.",
  "dismiss": "Volver",
  "jobs": {
    "agenda_summary": "Resumen de Agenda"
  },
  "runStatus": {
    "did_not_run": "Sin ejecutar",
    "pending": "Pendiente",
    "completed": "Completada",
    "running": "En curso",
    "failed": "Fallida"
  },
  "runCauses": {
    "start_window_passed": "Pasó la hora de inicio",
    "grant_revoked": "Permiso revocado"
  },
} as const;
