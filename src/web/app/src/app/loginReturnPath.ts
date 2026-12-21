const id = "[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}";
const knownRoutes = new RegExp(
  `^/(?:agenda(?:/members/${id})?|inbox|chats|lists(?:/${id})?|` +
  `documents(?:/(?:telegram-imports|search|${id}))?|meal-planning(?:/[0-9]{4}-[0-9]{2}-[0-9]{2})?|` +
  `recipes|areas(?:/${id})?|assets(?:/(?:new|${id}))?|settings)/?$`,
  "i",
);

export function loginReturnPath(pathname: string, search: string, hash = ""): string {
  if (!knownRoutes.test(pathname) || /[\u0000-\u0020\u007f]/.test(pathname + search + hash)) return "/";
  if ((search && !search.startsWith("?")) || (hash && !hash.startsWith("#"))) return "/";
  return pathname + search + hash;
}

export function sessionLoginUrl(returnPath: string): string {
  return `/api/session/login?${new URLSearchParams({ returnUrl: returnPath })}`;
}
