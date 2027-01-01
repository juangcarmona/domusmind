import { QueryClient } from "@tanstack/react-query";

// The shell and the invitation form share the same recipient-scoped notice cache.
export const recoveryNotices = new QueryClient();
