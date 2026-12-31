export type NavItem = {
  to: string;
  labelKey: string;
  /** Addresses of other sections of the same surface. */
  sections?: readonly string[];
  icon?: React.ReactNode;
};

export type NavGroup = {
  labelKey?: string;
  items: readonly NavItem[];
};

const isUnder = (pathname: string, base: string) => pathname === base || pathname.startsWith(`${base}/`);

export const isCurrentSurface = (pathname: string, item: NavItem) =>
  [item.to, ...item.sections ?? []].some(base => isUnder(pathname, base));
