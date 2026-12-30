import { useAppSelector } from "../../../store/hooks";
import { AccountSettingsSection } from "./AccountSettingsSection";
import { CalendarSubscriptionsSection } from "./CalendarSubscriptionsSection";
import { ConnectedCalendarsSection } from "./ConnectedCalendarsSection";
import { MemberAvatar } from "./avatar/MemberAvatar";

/** What belongs to the person who is signed in: who they are, their calendars and their account. */
export function ProfileSection() {
  const me = useAppSelector((s) => s.household.members.find((member) => member.isCurrentUser));
  const name = me?.preferredName || me?.name;

  return (
    <>
      {me && name && (
        <div className="settings-profile-identity">
          <MemberAvatar initial={me.avatarInitial ?? name[0].toUpperCase()} avatarIconId={me.avatarIconId} avatarColorId={me.avatarColorId} size={40} />
          <strong>{name}</strong>
        </div>
      )}
      <ConnectedCalendarsSection />
      <CalendarSubscriptionsSection />
      <AccountSettingsSection />
    </>
  );
}
