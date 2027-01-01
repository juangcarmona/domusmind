import { useAppSelector } from "../store/hooks";

export function useRemovalPermission() {
  const member = useAppSelector((s) => s.household.members.find((m) => m.isCurrentUser));
  return (creatorId?: string | null) =>
    member?.role === "Adult" || (member?.role === "Child" && creatorId === member.memberId);
}
