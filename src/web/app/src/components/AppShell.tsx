import { useMutation, useQuery } from "@tanstack/react-query";
import { recoveryNotices } from "../api/recoveryNotices";
import { request } from "../api/request";
import { isBffMode } from "../auth/authMode";
import { useTranslation as useUiTranslation } from "react-i18next";
import { useState, useRef, useEffect } from "react";
import { Link, NavLink, useLocation, useNavigate } from "react-router-dom";
import { useTranslation } from "react-i18next";
import { useAuth } from "../auth/AuthProvider";
import { useFamilyTabIdentity } from "./useFamilyTabIdentity";
import { HouseholdLogo } from "./HouseholdLogo";
import { ThemeToggle } from "./ThemeToggle";
import { useAppSelector } from "../store/hooks";
import { MemberAvatar } from "../features/settings/components/avatar/MemberAvatar";
import { AccountMenuLinks } from "./AccountMenuLinks";
import { NavRail } from "./NavRail";
import { useDocumentsAvailable } from "../features/documents/useDocumentsAvailable";
import { isCurrentSurface, type NavGroup, type NavItem } from "./navigation";

const IconAgenda = (
  <svg width="18" height="18" viewBox="0 0 18 18" fill="none" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
    <rect x="2" y="3" width="14" height="13" rx="2"/>
    <path d="M6 1v4M12 1v4M2 7h14"/>
  </svg>
);

const IconLists = (
  <svg width="18" height="18" viewBox="0 0 18 18" fill="none" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" aria-hidden="true">
    <line x1="7" y1="5" x2="15" y2="5"/>
    <line x1="7" y1="9" x2="15" y2="9"/>
    <line x1="7" y1="13" x2="15" y2="13"/>
    <circle cx="3.5" cy="5" r="1.2" fill="currentColor" stroke="none"/>
    <circle cx="3.5" cy="9" r="1.2" fill="currentColor" stroke="none"/>
    <circle cx="3.5" cy="13" r="1.2" fill="currentColor" stroke="none"/>
  </svg>
);

const IconAreas = (
  <svg width="18" height="18" viewBox="0 0 18 18" fill="none" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
    <rect x="2" y="2" width="6" height="6" rx="1"/>
    <rect x="10" y="2" width="6" height="6" rx="1"/>
    <rect x="2" y="10" width="6" height="6" rx="1"/>
    <rect x="10" y="10" width="6" height="6" rx="1"/>
  </svg>
);

const IconMeals = (
  <svg width="18" height="18" viewBox="0 0 18 18" fill="none" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
    <path d="M3 4h12M3 8h8M3 12h5"/>
    <circle cx="14" cy="12" r="2.5"/>
    <path d="M14 6v3.5"/>
  </svg>
);

const IconAssets = (
  <svg width="18" height="18" viewBox="0 0 18 18" fill="none" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
    <path d="M2.5 5.5 9 2l6.5 3.5v7L9 16l-6.5-3.5v-7ZM2.5 5.5 9 9l6.5-3.5M9 9v7"/>
  </svg>
);

const IconDocuments = (
  <svg width="18" height="18" viewBox="0 0 18 18" fill="none" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
    <path d="M5 2h5l4 4v9a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V3a1 1 0 0 1 1-1Z"/>
    <path d="M10 2v4h4M7 10h4M7 13h4"/>
  </svg>
);

const IconChats = (
  <svg width="18" height="18" viewBox="0 0 18 18" fill="none" stroke="currentColor" strokeWidth="1.5" strokeLinejoin="round" aria-hidden="true">
    <path d="M3 3h12v10H8l-4 3v-3H3z" />
  </svg>
);

const IconHomes = (
  <svg width="18" height="18" viewBox="0 0 18 18" fill="none" stroke="currentColor" strokeWidth="1.5" strokeLinejoin="round" aria-hidden="true">
    <path d="M2 8 9 2l7 6M4 7v9h10V7M7 16v-5h4v5" />
  </svg>
);

const DOCUMENTS: NavItem = { to: "/documents", labelKey: "documents", icon: IconDocuments };

const navGroups = (documentsAvailable: boolean): readonly NavGroup[] => [
  { items: [
    { to: "/agenda", labelKey: "agenda", icon: IconAgenda },
    { to: "/chats", labelKey: "chats", icon: IconChats, sections: ["/agents"] },
  ] },
  { labelKey: "groupFamily", items: [
    { to: "/lists", labelKey: "lists", icon: IconLists },
    { to: "/meal-planning", labelKey: "mealPlanning", icon: IconMeals, sections: ["/recipes"] },
    { to: "/areas", labelKey: "areas", icon: IconAreas },
  ] },
  { labelKey: "groupHome", items: [
    { to: "/homes", labelKey: "homes", icon: IconHomes },
    { to: "/assets", labelKey: "assets", icon: IconAssets },
    ...(documentsAvailable ? [DOCUMENTS] : []),
  ] },
];

export function AppShell({ children }: { children: React.ReactNode }) {
  const { t: uiText } = useUiTranslation("common");
  const { logout, user } = useAuth();
  const nav = useNavigate();
  const { t: tNav } = useTranslation("nav");
  const { t: tCommon } = useTranslation("common");
  const family = useAppSelector((s) => s.household.family);
  useFamilyTabIdentity(family?.name, family?.iconPng);
  const documentsAvailable = useDocumentsAvailable(family?.familyId);
  const groups = navGroups(documentsAvailable);
  const { pathname } = useLocation();

  const [avatarMenuOpen, setAvatarMenuOpen] = useState(false);
  const [drawerOpen, setDrawerOpen] = useState(false);
  const avatarMenuRef = useRef<HTMLDivElement>(null);

  // Close avatar dropdown on outside click
  useEffect(() => {
    function onOutside(e: MouseEvent) {
      if (avatarMenuRef.current && !avatarMenuRef.current.contains(e.target as Node)) {
        setAvatarMenuOpen(false);
      }
    }
    if (avatarMenuOpen) document.addEventListener("mousedown", onOutside);
    return () => document.removeEventListener("mousedown", onOutside);
  }, [avatarMenuOpen]);

  // Close drawer on Escape
  useEffect(() => {
    function onKey(e: KeyboardEvent) {
      if (e.key === "Escape") setDrawerOpen(false);
    }
    if (drawerOpen) document.addEventListener("keydown", onKey);
    return () => document.removeEventListener("keydown", onKey);
  }, [drawerOpen]);

  async function handleLogout() {
    setAvatarMenuOpen(false);
    await logout();
    nav("/login");
  }

  const members = useAppSelector((s) => s.household.members);
  const currentMember = members.find(
    (m) => m.authUserId === user?.userId || (user?.memberId != null && m.memberId === user?.memberId),
  );
  const userName = user?.displayName ?? user?.memberName ?? currentMember?.name ?? user?.email ?? "";

  return (
    <div className="app-layout">
      {/* Desktop navigation rail — hidden on mobile via CSS */}
      <NavRail groups={groups} />

      {/* Mobile header — hidden on desktop via CSS */}
      <header className="site-header">
        <button
          className="hamburger"
          aria-label={uiText("literal.openNavigation")}
          aria-expanded={drawerOpen}
          onClick={() => setDrawerOpen(true)}
          type="button"
        >
          <span />
          <span />
          <span />
        </button>

        <NavLink to="/" className="brand" aria-label={family?.name ?? "DomusMind"}>
          <HouseholdLogo className="brand-mark" />
          <span className="brand-name">{family?.name ?? "DomusMind"}</span>
        </NavLink>

        <div className="header-end" ref={avatarMenuRef}>
          <button
            className="user-avatar"
            style={{ background: "none", border: "none", padding: 0, cursor: "pointer", display: "flex" }}
            onClick={() => setAvatarMenuOpen((o) => !o)}
            aria-label={uiText("literal.openUserMenu")}
            title={userName}
            type="button"
          >
            <MemberAvatar
              initial={currentMember?.avatarInitial ?? userName[0]?.toUpperCase() ?? "?"}
              avatarIconId={currentMember?.avatarIconId}
              avatarColorId={currentMember?.avatarColorId}
              size={32}
            />
          </button>
          <ThemeToggle />
          {avatarMenuOpen && (
            <div className="avatar-menu" role="menu">
              <AccountMenuLinks className="avatar-menu-item" onSelect={() => setAvatarMenuOpen(false)} />
              <div className="avatar-menu-divider" role="separator" />
              <button
                className="avatar-menu-item avatar-menu-item--danger"
                role="menuitem"
                onClick={handleLogout}
                type="button"
              >
                {tNav("signOut")}
              </button>
            </div>
          )}
        </div>
      </header>

      {/* Mobile navigation drawer */}
      {drawerOpen && (
        <>
          <div
            className="drawer-backdrop"
            aria-hidden="true"
            onClick={() => setDrawerOpen(false)}
          />
          <nav className="mobile-drawer" aria-label={uiText("literal.mobileNavigation")}>
            <div className="mobile-drawer-header">
              <NavLink to="/" className="brand" onClick={() => setDrawerOpen(false)}>
                <HouseholdLogo className="brand-mark" />
                <span>{family?.name ?? "DomusMind"}</span>
              </NavLink>
              <button
                className="drawer-close"
                aria-label={tCommon("close")}
                onClick={() => setDrawerOpen(false)}
                type="button"
              >
                ✕
              </button>
            </div>
            {groups.map(({ labelKey: group, items }) => (
              <div key={group ?? "daily"}>
                {group && <p className="nav-group-title" aria-hidden="true">{tNav(group as never)}</p>}
                <ul aria-label={group && tNav(group as never)}>
                  {items.map(item => {
                    const current = isCurrentSurface(pathname, item);
                    return <li key={item.to}>
                      <Link to={item.to} className={current ? "active" : undefined} aria-current={current ? "page" : undefined}
                        onClick={() => setDrawerOpen(false)}>
                        {tNav(item.labelKey as never)}
                      </Link>
                    </li>;
                  })}
                </ul>
              </div>
            ))}
          </nav>
        </>
      )}

      <main className="app-main">
        {isBffMode() && user && <RecoveryNotices key={user.userId} userId={user.userId} />}
        {children}
      </main>
    </div>
  );
}
function RecoveryNotices({ userId }: { userId: string }) {
  const { t } = useTranslation("auth");
  const queryKey = ["recovery-notices", userId];
  const { data } = useQuery({
    queryKey,
    queryFn: ({ signal }) => request<{ id: string; name: string; sentAtUtc: string; isTarget: boolean }[]>(
      "/api/access/recovery-notices", { signal }),
    refetchInterval: 60_000,
  }, recoveryNotices);
  const dismiss = useMutation({
    mutationFn: (id: string) => request<void>(`/api/access/recovery-notices/${id}`, { method: "DELETE" }),
    onSuccess: () => recoveryNotices.invalidateQueries({ queryKey }),
  }, recoveryNotices);
  if (!data?.length) return null;
  return <aside role="status" className="page-wrap">
    <div style={{ maxHeight: "25vh", overflowY: "auto" }}>
      {data.map(({ id, name, sentAtUtc, isTarget }) => <p key={id}>
        {isTarget ? t("recoveryTargetNotice") : t("recoveryNotice", { name })} · {new Date(sentAtUtc).toLocaleString()}
        <button className="btn btn-ghost" disabled={dismiss.isPending} onClick={() => dismiss.mutate(id)}>{t("closeNotice")}</button>
      </p>)}
    </div>
    {dismiss.isError && <p role="alert">{t("common:error")}</p>}
  </aside>;
}
