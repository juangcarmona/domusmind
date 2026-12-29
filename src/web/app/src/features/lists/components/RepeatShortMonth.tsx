import { useTranslation } from "react-i18next";
import { ShortMonthQuestion, type ShortMonthAnswer } from "../../../components/ShortMonthQuestion";
import { uncertainDay } from "../utils";

interface RepeatShortMonthProps {
  name: string;
  freq: string;
  /** The first day of the repeat, as yyyy-MM-dd. */
  startsOn: string;
  answer: ShortMonthAnswer | null;
  onAnswer: (answer: ShortMonthAnswer) => void;
}

/** The question about the short months for the repeat of a list item. It shows nothing when the day always comes. */
export function RepeatShortMonth({ name, freq, startsOn, answer, onAnswer }: RepeatShortMonthProps) {
  const { t } = useTranslation("lists");
  const day = uncertainDay(freq, startsOn);
  if (day === null) return null;
  return (
    <ShortMonthQuestion
      name={name}
      question={t("shortMonthQuestion", { day })}
      lastLabel={t("shortMonthLastDay")}
      skipLabel={t("shortMonthSkip", { day })}
      answer={answer}
      onAnswer={onAnswer}
    />
  );
}
