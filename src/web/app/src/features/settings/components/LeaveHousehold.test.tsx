import { renderToStaticMarkup } from "react-dom/server";
import { expect, it, vi } from "vitest";
import { DeparturePrompt } from "./LeaveHousehold";

vi.mock("react-i18next", () => ({
  useTranslation: () => ({ t: (key: string) => key }),
}));

it.each([1, 2, 3])("explains the consequences and allows cancellation at step %i", step => {
  const html = renderToStaticMarkup(<DeparturePrompt step={step} busy={false} confirm={vi.fn()} cancel={vi.fn()} />);
  expect(html).toContain("departure.consequences");
  expect(html).toContain("departure.cancel");
  expect(html).toContain(step === 3 ? "departure.leave" : "departure.confirm");
});
