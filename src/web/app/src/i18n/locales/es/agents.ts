export default {
  "directory": "Agentes",
  "automations": "Automatizaciones",
  "directoryFailed": "No se pudieron cargar los agentes de la casa.",
  "loadingAgents": "Cargando agentes…",
  "noAgents": "No hay agentes en la casa.",
  "familyAgents": "Agentes de la casa",
  "familyAgent": "Agente de la casa",
  "openChat": "Consultar a Owl en Chats",
  "capabilities": "En qué puede ayudarte",
  "delegates": "Colabora con",
  "agentUnavailable": "Agente no disponible",
  "backToAgents": "Volver a Agentes",
  "activateAutomation": "Activar",
  "pauseAutomation": "Pausar",
  "resumeAutomation": "Reanudar",
  "runAutomation": "Ejecutar una vez",
  "confirmAutomation": "Confirmar · {{action}}",
  "automationFailed": "No se pudo completar la acción. Actualiza el estado y vuelve a intentarlo.",
  "automationUpdated": "Automatización actualizada.",
  "nextRun": "Próxima ejecución",
  "currentState": "Estado",
  "triggerState": {
    "disabled": "Desactivada",
    "paused": "Pausada",
    "enabled": "Activa"
  },
  "catalog": {
    "owl": {
      "name": "Owl",
      "role": "Asistente de la casa",
      "description": "Responde preguntas de la casa y pide ayuda a otros agentes cuando hace falta."
    },
    "beaver": {
      "name": "Beaver",
      "role": "Especialista en documentos",
      "description": "Busca información en los documentos de la casa a los que tienes acceso."
    }
  },
  "tools": {
    "search_knowledge": "Buscar en documentos autorizados",
    "ask_specialist": "Pedir ayuda a un especialista",
    "read_specialist_result": "Leer la respuesta del especialista",
    "read_home": "Consultar información disponible de la casa",
    "offer_home_action": "Proponer una acción sobre un dispositivo para que la confirmes"
  },
  notices: "Avisos",
  noticesFailed: "No se pudieron cargar los avisos.",
  loadingNotices: "Cargando avisos…",
  noNotices: "Todavía no hay avisos.",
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
    "source-change-summary": "Resumen de Agenda"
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
