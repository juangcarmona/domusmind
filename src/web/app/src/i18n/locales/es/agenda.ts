export default {
  "googleCalendarPartial": "La Agenda puede estar incompleta porque Google Calendar no está al día para {{account}}.",
  "calendarLastRefresh": "Última actualización correcta: {{time}}.",
  "calendarConnections": "Conexiones de calendario",
  "outlookExpired": "Outlook necesita que vuelvas a conectarte. Hasta entonces, sus eventos no se actualizan.",
  "outlookReconnect": "Volver a conectar",
  "addFor": "Añadir para {{name}}, {{date}}",
  "pausedRoutines": "Rutinas en pausa ({{count}})",
  "timelineNotes": {
    "title": "Notas de la agenda",
    "add": "Añadir nota",
    "text": "Nota",
    "save": "Guardar nota",
    "cancel": "Cancelar",
    "saveFailed": "No se pudo guardar la nota.",
    "loadFailed": "No se pudieron cargar las notas.",
    "retry": "Reintentar"
  },
  "nav": {
    "back": "Volver",
    "prevDay": "Día anterior",
    "nextDay": "Día siguiente",
    "prevWeek": "Semana anterior",
    "nextWeek": "Semana siguiente",
    "prevMonth": "Mes anterior",
    "nextMonth": "Mes siguiente",
    "today": "Hoy"
  },
  "views": {
    "day": "Día",
    "week": "Semana",
    "month": "Mes"
  },
  "day": {
    "backlog": "Pendientes",
    "timeline": "Línea de tiempo",
    "nothingScheduled": "--- Nada programado ---",
    "noBacklogItems": "No hay elementos sin programar",
    "completedSection": "Completado",
    "allDay": "Todo el día",
    "overdue": "Vencido",
    "unscheduled": "Sin programar",
    "summary": {
      "overdue": "{{count}} vencido",
      "untimed": "{{count}} no programado",
      "timed": "{{count}} programado",
      "done": "{{count}} hecho"
    },
    "timed": "Programado",
    "drillIn": "Abrir vista del día"
  },
  "week": {
    "title": "Semana",
    "empty": "Nada esta semana",
    "dayStrip": "Días de la semana"
  },
  "month": {
    "title": "Mes",
    "empty": "Nada este mes"
  },
  "loading": "Cargando…",
  "error": "Error al cargar la agenda.",
  "shared": {
    "label": "Compartido"
  },
  "memberNotFound": "Miembro no encontrado.",
  "addEntry": "Añadir entrada",
  "dateCard": {
    "today": "Hoy"
  },
  "item": {
    "calendar": "Calendario",
    "location": "Lugar",
    "externalEntryLoading": "Cargando los detalles…",
    "externalEntryUnavailable": "Este evento ya no está disponible.",
    "externalEntryLoadFailed": "No se ha podido cargar el evento.",
    "listItemNotFound": "No se ha encontrado el elemento.",
    "entryNotFound": "No se ha encontrado.",
    "entryLoadFailed": "No se ha podido cargar.",
    "typeListItem": "Elemento de lista",
    "checked": "Marcado",
    "unchecked": "Sin marcar",
    "listName": "Lista",
    "itemArea": "Área",
    "targetMember": "Para",
    "timeSummary": "Cuándo",
    "note": "Nota",
    "openInLists": "Abrir en Listas",
    "openLinkedList": "Abrir {{name}}, quedan {{count}}",
    "edit": "Editar",
    "openInProvider": "Abrir en Outlook",
    "externalCalendar": "Calendario externo",
    "importedReadOnly": "Importado · solo lectura",
    "readOnly": "Solo lectura",
    "typeRoutine": "Rutina",
    "typeTask": "Tarea",
    "typePlan": "Plan",
    "participants": "Participantes",
    "status": "Estado",
    "dueDate": "Fecha límite",
    "noDueDate": "Sin fecha límite",
    "recurrence": "Recurrencia",
    "scope": "Ámbito",
    "externalHydrationError": "No se pudo cargar la entrada.",
    "listItemHydrationError": "No se pudo cargar el elemento de la lista."
  },
  "inspector": {
    "idleHint": "Selecciona un elemento para ver sus detalles.",
    "loadIssue": "Selección no disponible"
  },
  "sharing": {
    "loadError": "No se pudo cargar la visibilidad del evento.",
    "detail": "Visibilidad familiar",
    "inherit": "Calendario predeterminado",
    "full": "Detalles completos",
    "label": "Mostrar una etiqueta y la hora",
    "labelText": "Etiqueta, por ejemplo Trabajo",
    "providerPrivate": "Los eventos privados de Outlook y los eventos que esperan una verificación de privacidad muestran solo Ocupado y su hora.",
    "identityWarning": "Si Outlook vuelve a crear o mueve un evento, es posible que se pierda su elección individual y se aplique el nuevo calendario predeterminado. Si ese valor predeterminado muestra todos los detalles, los detalles originales pueden volverse visibles. Para eventos confidenciales, utilice un calendario predeterminado reducido.",
    "saveError": "No se pudo guardar la visibilidad. Por favor inténtalo de nuevo.",
    "saving": "Guardando…",
    "save": "Guardar visibilidad"
  },
  "household": "Familiar"
} as const;
