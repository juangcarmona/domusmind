import { useEffect, useState } from "react";
import { listFamilyAgents, type FamilyAgent } from "../../agents/agentsApi";
import { personalAgentChatApi, type PersonalAgentChatOption } from "../../agents/personal/personalAgentChatApi";

export function useChatAgentOptions(personalRevision = 0) {
  const [family, setFamily] = useState<FamilyAgent[]>();
  const [familyUnavailable, setFamilyUnavailable] = useState(false);
  const [personal, setPersonal] = useState<PersonalAgentChatOption[]>([]);

  useEffect(() => {
    const controller = new AbortController();
    void listFamilyAgents(controller.signal).then(result => {
      if (!controller.signal.aborted) setFamily(result);
    }).catch(() => { if (!controller.signal.aborted) setFamilyUnavailable(true); });
    return () => controller.abort();
  }, []);

  useEffect(() => {
    let controller: AbortController | undefined;
    function load() {
      controller?.abort();
      const request = new AbortController();
      controller = request;
      void personalAgentChatApi.listOptions(request.signal).then(result => {
        if (!request.signal.aborted) setPersonal(result);
      }).catch(() => { if (!request.signal.aborted) setPersonal([]); });
    }
    load();
    window.addEventListener("focus", load);
    return () => {
      window.removeEventListener("focus", load);
      controller?.abort();
    };
  }, [personalRevision]);

  return { family, familyUnavailable, personal };
}
