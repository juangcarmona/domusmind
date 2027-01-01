import { renderToStaticMarkup } from "react-dom/server";
import { expect, it, vi } from "vitest";
import { MemberCard } from "./MemberCard";
import { EditPersonModal } from "./modals/EditPersonModal";
import { OidcAccessInvitation } from "./OidcAccessInvitation";

vi.mock("react-i18next", () => ({ useTranslation: () => ({ t: (key: string) => key }) }));
vi.mock("../../../store/hooks", () => ({ useAppDispatch: () => vi.fn(), useAppSelector: () => "light" }));
vi.mock("../../../store/householdThunks", () => ({ fetchMembers: vi.fn() }));
vi.mock("../../../auth/authMode", () => ({ isBffMode: () => false }));

const manager = {
  memberId: "emil", familyId: "household", name: "Emil", preferredName: null, role: "Adult",
  isManager: true, isCurrentUser: false, birthDate: null, joinedAtUtc: "", authUserId: "account",
  accessStatus: "Active" as const, linkedEmail: "emil@example.test", hasAccount: true,
  canGrantAccess: false, canEdit: true, avatarInitial: "E", avatarIconId: null, avatarColorId: null,
};

it("keeps another manager's access controls out of the directory", () => {
  const html = renderToStaticMarkup(<MemberCard m={manager} isCurrentUserManager
    onSelect={vi.fn()} onGrantAccess={vi.fn()} onRegenPassword={vi.fn()} onDisable={vi.fn()} onEnable={vi.fn()}
    regenMemberId={null} regenResult={null} regenSaving={false} regenError={null}
    disableSaving={null} disableError={null} enableSaving={null} enableError={null} />);
  expect(html).not.toContain("disableAccess");
  expect(html).not.toContain("regeneratePassword");
});

it("allows a profile edit while keeping the other manager's role and designation", () => {
  const html = renderToStaticMarkup(<EditPersonModal member={manager} canChangeRole
    saving={false} error={null} onSave={vi.fn()} onClose={vi.fn()} />);
  expect(html).toContain("managerProtected");
  expect(html).not.toContain('type="checkbox"');
  expect(html).not.toContain("<select");
});

it("keeps the existing recipient when replacing another manager's invitation", () => {
  const html = renderToStaticMarkup(<OidcAccessInvitation {...manager} initialEmail={manager.linkedEmail}
    isManager pending />);
  expect(html).not.toContain("revokeInvitation");
  expect(html).toContain("readOnly");
  expect(html).toContain("createInvitation");
});

it.each([false, true])("offers resignation only with another active manager (%s)", canResign => {
  const html = renderToStaticMarkup(<EditPersonModal member={{ ...manager, isCurrentUser: true }}
    canChangeRole canResign={canResign} saving={false} error={null} onSave={vi.fn()} onClose={vi.fn()} />);
  expect(html).toContain(canResign ? "ownManagerRole" : "lastManager");
  expect(html.includes('type="checkbox"')).toBe(canResign);
  expect(html.includes("<select")).toBe(canResign);
  expect(html).not.toContain('value="Pet"');
});
