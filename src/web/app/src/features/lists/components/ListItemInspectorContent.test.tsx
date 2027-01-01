import { renderToStaticMarkup } from "react-dom/server";
import { expect, it, vi } from "vitest";
import { ListItemInspectorContent } from "./ListItemInspectorContent";

vi.mock("react-i18next", () => ({ useTranslation: () => ({ t: (key: string) => key }) }));
vi.mock("../../../store/hooks", () => ({ useAppSelector: () => false }));

it.each([true, false])("shows the item's actual audience when isPrivate is %s", isPrivate => {
  const item = {
    itemId: "item", name: "Bread", checked: false, quantity: null, note: null, order: 0,
    importance: false, dueDate: null, reminder: null, repeat: null, itemAreaId: null, targetMemberId: null,
  };
  const detail = {
    isPrivate, listId: "list", name: "Picnic", kind: "shopping", color: null, areaId: null,
    linkedEntityType: null, linkedEntityId: null, linkedPlanId: null, linkedPlanDisplayName: null,
    linkedMealPlanWeekStart: null, uncheckedCount: 1, isArchived: false, items: [item],
  };
  const noop = vi.fn();
  const html = renderToStaticMarkup(<ListItemInspectorContent
    item={item} detail={detail} areas={[]} members={[]} linkedArea={null} linkedEntityLabel={null}
    nameDraft="Bread" qtyDraft="" noteDraft="" dueDateDraft="" reminderDraft="" repeatFreq=""
    repeatDays={[]} repeatAnswer={null} repeatStartsOn="" itemAreaDraft="" targetMemberDraft=""
    saving={false} readOnly={false} hasTemporalDraft={false} itemHasTemporal={false}
    onClose={noop} onToggle={noop} onImportanceToggle={noop} onNameChange={noop} onQtyChange={noop}
    onNoteChange={noop} onBaseFieldsBlur={noop} onDueDateChange={noop} onReminderChange={noop}
    onRepeatFreqChange={noop} onRepeatDayToggle={noop} onRepeatAnswer={noop} onTemporalBlur={noop}
    onClearTemporal={noop} onLinkedEventClick={noop} onItemAreaChange={noop} onTargetMemberChange={noop}
  />);
  expect(html).toContain(isPrivate ? "scopePrivate" : "scopeHousehold");
  if (isPrivate) {
    expect(html).not.toContain("scopeHousehold");
    expect(html).not.toContain("householdScoped");
  } else {
    expect(html).toContain("householdScoped");
  }
});
