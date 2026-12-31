const id = "[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}";
const knownRoutes = new RegExp(
  `^/(?:agenda(?:/members/${id})?|chats|lists(?:/${id})?|` +
  `documents(?:/(?:telegram-imports|search|${id}))?|meal-planning(?:/[0-9]{4}-[0-9]{2}-[0-9]{2})?|` +
  `recipes|areas(?:/${id})?|assets(?:/(?:new|${id}))?|settings|account|family-settings|about|agents(?:/[a-z0-9-]+)?|homes(?:/${id}(?:/manage)?)?|` +
  `administration(?:/[a-z]+){0,3})/?$`,
  "i",
);

export function loginReturnPath(pathname: string, search: string, hash = ""): string {
  if (!knownRoutes.test(pathname)) return "/";
  const hasControlOrSpace = Array.from(pathname + search + hash).some(character => {
    const code = character.charCodeAt(0);
    return code <= 32 || code === 127;
  });
  if (hasControlOrSpace) return "/";
  if ((search && !search.startsWith("?")) || (hash && !hash.startsWith("#"))) return "/";
  return pathname + search + hash;
}

export function sessionLoginUrl(returnPath: string): string {
  return `/api/session/login?${new URLSearchParams({ returnUrl: returnPath })}`;
}
