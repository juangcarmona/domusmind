export function parseDaysOfMonth(raw: string): number[] {
  return raw
    .split(",")
    .map((part) => parseInt(part.trim(), 10))
    .filter((day) => !isNaN(day) && day >= 1 && day <= 31);
}

/**
 * The days that do not come every month or, for a yearly routine, every year.
 * `never` says that one of them never comes, such as 31 April.
 */
export function skippedDays(raw: string, month: number | null): { days: number[]; never: boolean } {
  const always = month === null ? 28 : new Date(2027, month, 0).getDate();
  const sometimes = month === null ? 31 : new Date(2028, month, 0).getDate();
  const days = [...new Set(parseDaysOfMonth(raw))].filter((day) => day > always).sort((a, b) => a - b);
  return { days, never: days.some((day) => day > sometimes) };
}
