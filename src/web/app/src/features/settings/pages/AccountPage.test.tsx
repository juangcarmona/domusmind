import { renderToStaticMarkup } from "react-dom/server";
import { beforeEach, expect, it, vi } from "vitest";
import { AccountPage } from "./AccountPage";

const household = vi.hoisted(() => ({ members: [] as { role: string; isCurrentUser: boolean }[] }));
vi.mock("../../../store/hooks", () => ({ useAppSelector: (select: (state: unknown) => unknown) => select({ household }) }));
vi.mock("react-i18next", () => ({ useTranslation: () => ({ t: (key: string) => key }) }));
vi.mock("../components/SettingsTabs", () => ({ SettingsTabs: ({ sections }: { sections: { key: string; content: React.ReactNode }[] }) =>
  <>{sections.map(section => <section key={section.key} data-tab={section.key}>{section.content}</section>)}</> }));
vi.mock("../components/ProfileSection", () => ({ ProfileSection: () => null }));
vi.mock("../components/AccountSettingsSection", () => ({ AccountSettingsSection: () => null }));
vi.mock("../components/ConnectedCalendarsSection", () => ({ ConnectedCalendarsSection: () => null }));
vi.mock("../components/CalendarSubscriptionsSection", () => ({ CalendarSubscriptionsSection: () => null }));
vi.mock("../components/GmailConnectionsSection", () => ({ GmailConnectionsSection: () => <span>Gmail connections</span> }));

beforeEach(() => { household.members = []; });

it("keeps adult Gmail connections in their own account tab", () => {
  household.members = [{ role: "Adult", isCurrentUser: true }];
  const html = renderToStaticMarkup(<AccountPage />);
  expect(html).toContain('<section data-tab="gmail"><span>Gmail connections</span></section>');
  expect(html).not.toContain('<section data-tab="calendars"><span>Gmail connections</span>');
});

it.each(["Child", "Pet", "unknown"])("does not mount Gmail for a current %s member", role => {
  household.members = [{ role, isCurrentUser: true }, { role: "Adult", isCurrentUser: false }];
  expect(renderToStaticMarkup(<AccountPage />)).not.toContain("Gmail connections");
});

it("does not mount Gmail before the current member is known", () => {
  expect(renderToStaticMarkup(<AccountPage />)).not.toContain("Gmail connections");
});
