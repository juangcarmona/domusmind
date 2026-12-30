import { useEffect, useState } from "react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { useAuth } from "../../../../auth/AuthProvider";
import { IsolatedSuricataScreen } from "./IsolatedSuricataScreen";
import "../../../chats/pages/chats.css";
import "../../personal/personalAgentChat.css";
import "./isolatedSuricata.css";

export function OperatorIsolatedSuricataPage() {
  const { user } = useAuth();
  return user ? <PrivateSession key={user.userId} owner={user.userId} /> : null;
}

function PrivateSession({ owner }: { owner: string }) {
  const [client] = useState(() => new QueryClient({ defaultOptions: {
    queries: { retry: false, gcTime: 0, staleTime: 0, refetchOnWindowFocus: true }, mutations: { retry: false, gcTime: 0 },
  } }));
  useEffect(() => () => { void client.cancelQueries(); client.clear(); }, [client]);
  return <QueryClientProvider client={client}><IsolatedSuricataScreen owner={owner} /></QueryClientProvider>;
}
