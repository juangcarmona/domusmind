import { expect, it, vi } from "vitest";
import { renderToStaticMarkup } from "react-dom/server";
import { ItemRow } from "./ItemRow";
import type { SharedListItemDetail } from "../../../api/types/listTypes";

vi.mock("react-i18next", () => ({ useTranslation: () => ({ t: (key: string) => key }) }));
vi.mock("../../../store/hooks", () => ({ useAppDispatch: () => vi.fn(), useAppSelector: () => false }));

it.each([false, true])("offers a native detail button in grid mode %s, including read-only lists", gridMode => {
  const item = { itemId: "item", name: "Bread", checked: false, importance: false } as SharedListItemDetail;
  const html = renderToStaticMarkup(<ItemRow item={item} listId="list" gridMode={gridMode} readOnly onSelect={vi.fn()} />);
  expect(html).toMatch(/<button[^>]*type="button"[^>]*class="li-row__body"/);
  expect(html).toMatch(/class="li-row__body"[^>]*>.*Bread/);
  expect(html).not.toMatch(/<button[^>]*class="li-row__body"[^>]*disabled/);
});
