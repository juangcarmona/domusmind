import { useState, type FormEvent } from "react";
import { useTranslation } from "react-i18next";
import { useAppSelector } from "../../../store/hooks";
import { telegramApi } from "./telegramApi";
import { TelegramReason } from "./TelegramReason";
import type { IssuedChallenge, Run, Snapshot } from "./types";

type Step = "group" | "you" | "everyone";
type Props = { data: Snapshot; run: Run };

/** Links the family group in three steps and shows only the one that is pending. */
export function TelegramSetup({ data, run }: Props) {
  const { t } = useTranslation("telegram");
  const { pairing, bindings, canManage } = data.integration;
  const current: Step = !pairing ? "group" : !bindings.some(binding => binding.isOwn) ? "you" : "everyone";
  const steps: Step[] = ["group", "you", "everyone"];

  return (
    <section className="telegram-card" aria-labelledby="telegram-setup-title">
      <h3 id="telegram-setup-title">{t("setup.title")}</h3>
      <ol className="telegram-steps">
        {steps.map(step => (
          <li key={step} aria-current={step === current ? "step" : undefined}
            className={steps.indexOf(step) < steps.indexOf(current) ? "telegram-step-done" : undefined}>
            <strong>{t(`setup.${step}.title`)}</strong>
            {step === current && step === "group" && (canManage ? <GroupStep data={data} run={run} /> : <p>{t("setup.managerFirst")}</p>)}
            {step === current && step === "you" && <YouStep data={data} run={run} />}
            {step === current && step === "everyone" && (canManage ? <EveryoneStep data={data} run={run} /> : <p>{t("setup.managerLast")}</p>)}
          </li>
        ))}
      </ol>
      {pairing && canManage && <DisconnectButton familyId={data.familyId} run={run} />}
    </section>
  );
}

function GroupStep({ data, run }: Props) {
  const { t } = useTranslation("telegram");
  const { botUsername, suggestedChatId, suggestedChatTitle, problem } = data.setup;
  const [chatId, setChatId] = useState("");

  function link(event: FormEvent) {
    event.preventDefault();
    void run(() => telegramApi.pair(data.familyId, chatId));
  }

  return (
    <>
      <p>
        {t("setup.group.help")}{" "}
        {botUsername && <a href={`https://t.me/${encodeURIComponent(botUsername)}`} target="_blank" rel="noreferrer">@{botUsername}</a>}
      </p>
      <p>{t("setup.group.onlyBot")}</p>
      {problem && problem !== "stream_unavailable" && <TelegramReason reason={problem} />}
      {suggestedChatId && (
        <button type="button" className="btn btn-primary" onClick={() => void run(() => telegramApi.pair(data.familyId, suggestedChatId))}>
          {t("setup.group.use", { group: suggestedChatTitle })}
        </button>
      )}
      {!suggestedChatId && <p role="status">{t("setup.group.waiting")}</p>}
      <details>
        <summary>{t("setup.group.byNumber")}</summary>
        <form className="telegram-form" onSubmit={link}>
          <label className="settings-field">
            <span>{t("setup.group.number")}</span>
            <input value={chatId} pattern="-[0-9]+" maxLength={20} required onChange={event => setChatId(event.target.value)} />
          </label>
          <button type="submit" className="btn btn-secondary">{t("setup.group.link")}</button>
        </form>
      </details>
    </>
  );
}

function YouStep({ data, run }: Props) {
  const { t } = useTranslation("telegram");
  const challenge = data.integration.ownChallenge;
  const [issued, setIssued] = useState<IssuedChallenge>();
  const [copied, setCopied] = useState(false);
  const command = issued?.challengeId === challenge?.id ? issued?.instruction : undefined;

  if (challenge?.observedTelegramUserId) return (
    <>
      <p>{t("setup.you.seen", { id: challenge.observedTelegramUserId })}</p>
      <div className="telegram-actions">
        <button type="button" className="btn btn-primary" onClick={() => void run(() => telegramApi.confirm(data.familyId, challenge.id))}>
          {t("setup.you.confirm")}
        </button>
        <button type="button" className="btn btn-secondary" onClick={() => void request()}>{t("setup.you.again")}</button>
      </div>
    </>
  );

  async function request() {
    setCopied(false);
    setIssued(await run(() => telegramApi.challenge(data.familyId)));
  }

  return (
    <>
      <p>{t("setup.you.help", { group: data.integration.pairing?.chatTitle })}</p>
      {command ? (
        <>
          <code className="telegram-command">{command}</code>
          <div className="telegram-actions">
            <button type="button" className="btn btn-primary" onClick={() => void navigator.clipboard.writeText(command).then(() => setCopied(true))}>
              {t(copied ? "setup.you.copied" : "setup.you.copy")}
            </button>
          </div>
          <p role="status">{t("setup.you.waiting")}</p>
        </>
      ) : (
        <button type="button" className="btn btn-primary" onClick={() => void request()}>{t("setup.you.start")}</button>
      )}
    </>
  );
}

function EveryoneStep({ data, run }: Props) {
  const { t } = useTranslation("telegram");
  const members = useAppSelector(state => state.household.members);
  const { bindings, pairing } = data.integration;
  const names = bindings.map(binding => {
    const member = members.find(item => item.memberId === binding.personId);
    return member?.preferredName || member?.name || t("setup.everyone.somebody");
  });

  return (
    <>
      <p>{t("setup.everyone.help")}</p>
      <ul>{names.map((name, index) => <li key={bindings[index].id}>{name}</li>)}</ul>
      {pairing?.reason && pairing.reason !== "audience_unverified" && <TelegramReason reason={pairing.reason} />}
      {data.setup.problem && <TelegramReason reason={data.setup.problem} />}
      <button type="button" className="btn btn-primary" disabled={!data.setup.receiverConnected || data.setup.botAdministrator !== true}
        onClick={() => void run(() => telegramApi.attest(data.familyId, bindings.map(binding => binding.id)))}>
        {t("setup.everyone.confirm", { count: bindings.length })}
      </button>
    </>
  );
}

export function DisconnectButton({ familyId, run }: { familyId: string; run: Run }) {
  const { t } = useTranslation("telegram");
  return (
    <button type="button" className="btn btn-secondary" onClick={() => {
      if (window.confirm(t("group.disconnectConfirm"))) void run(() => telegramApi.disconnect(familyId));
    }}>{t("group.disconnect")}</button>
  );
}
