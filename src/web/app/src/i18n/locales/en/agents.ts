export default {
  ask: "Ask the agents",
  requestDescription: "Send an individual request to your household agents.",
  question: "Your question",
  send: "Send",
  sending: "Sending…",
  cancel: "Cancel request",
  refresh: "Refresh status",
  answer: "Answer",
  contributors: "Participating agents",
  connectionLost: "The request status could not be refreshed.",
  actionFailed: "The operation could not be completed. Try again.",
  status: {
    queued: "Request queued",
    claimed: "The agents are working",
    completed: "Request completed",
    failed: "The agents could not complete the request",
    expired: "The request expired",
    cancelled: "Request cancelled",
  },
  contribution: { pending: "Pending", completed: "Completed", failed: "Failed", cancelled: "Cancelled" },
  "operations": "Agent operations",
  "operatorsOnly": "Your account needs operator access to view runs.",
  "operationLoadFailed": "Could not load operations.",
  "loadingOperations": "Loading operations…",
  "noTriggers": "There are no agent automations yet.",
  "trigger": "Automation",
  "chooseTrigger": "Select an automation",
  "runs": "Runs",
  "noRuns": "There are no runs yet.",
  "retry": "Retry",
  "confirmRetry": "Confirm retry",
  "retryFailed": "Could not retry the run. Refresh its status.",
  "dismiss": "Go back",
  "jobs": {
    "agenda_summary": "Agenda summary"
  },
  "runStatus": {
    "did_not_run": "Did not run",
    "pending": "Pending",
    "completed": "Completed",
    "running": "Running",
    "failed": "Failed"
  },
  "runCauses": {
    "start_window_passed": "The start window passed",
    "grant_revoked": "Access was revoked"
  },
} as const;
