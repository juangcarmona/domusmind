export function loginReturnPath(pathname: string, search: string): string {
  return pathname === "/inbox" || pathname === "/settings" ? pathname + search : "/";
}
