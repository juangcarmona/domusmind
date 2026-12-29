export type ShortMonthAnswer = "last" | "skip";

interface ShortMonthQuestionProps {
  /** Makes the two options one group, so it is different for each form on the page. */
  name: string;
  question: string;
  lastLabel: string;
  /** Absent when the day never comes, so there is nothing to keep. */
  skipLabel?: string;
  answer: ShortMonthAnswer | null;
  onAnswer: (answer: ShortMonthAnswer) => void;
}

/** Asks what to do with a day that does not come every month or every year. The product never decides it alone. */
export function ShortMonthQuestion({ name, question, lastLabel, skipLabel, answer, onAnswer }: ShortMonthQuestionProps) {
  const options: [ShortMonthAnswer, string | undefined][] = [["last", lastLabel], ["skip", skipLabel]];
  return (
    <fieldset className="form-group short-months">
      <legend>{question}</legend>
      {options.map(([value, label]) => label && (
        <label key={value}>
          <input type="radio" name={name} required checked={answer === value} onChange={() => onAnswer(value)} />
          {label}
        </label>
      ))}
    </fieldset>
  );
}
