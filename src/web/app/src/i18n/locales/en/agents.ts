export default {
  "directory": "Agents",
  "automations": "Automations",
  "directoryFailed": "Could not load household agents.",
  "loadingAgents": "Loading agents…",
  "noAgents": "There are no household agents.",
  "familyAgents": "Household agents",
  "familyAgent": "Household agent",
  "openChat": "Ask Owl in Chats",
  "capabilities": "What this agent can help with",
  "delegates": "Works with",
  "agentUnavailable": "Agent unavailable",
  "backToAgents": "Back to agents",
  "activateAutomation": "Enable",
  "pauseAutomation": "Pause",
  "resumeAutomation": "Resume",
  "runAutomation": "Run once",
  "confirmAutomation": "Confirm {{action}}",
  "automationFailed": "Could not complete the action. Refresh and try again.",
  "automationUpdated": "Automation updated.",
  "nextRun": "Next run",
  "currentState": "Status",
  "triggerState": {
    "disabled": "Disabled",
    "paused": "Paused",
    "enabled": "Enabled"
  },
  "catalog": {
    "owl": {
      "name": "Owl",
      "role": "Household assistant",
      "description": "Handles household questions and asks specialists for help."
    },
    "beaver": {
      "name": "Beaver",
      "role": "Document specialist",
      "description": "Looks up information in household documents that the requester may access."
    }
  },
  "tools": {
    "search_knowledge": "Search permitted documents",
    "ask_specialist": "Ask a specialist for help",
    "read_specialist_result": "Read the specialist’s answer",
    "read_home": "Read available home information",
    "offer_home_action": "Propose a device action for your confirmation"
  },
  notices: "Notices",
  noticesFailed: "Could not load notices.",
  loadingNotices: "Loading notices…",
  noNotices: "There are no notices yet.",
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
    "source-change-summary": "Agenda summary"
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
