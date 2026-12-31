# Receiver continuity process qualification

Run against an explicitly disposable PostgreSQL instance:

```bash
DOMUSMIND_TEST_POSTGRES='Host=127.0.0.1;Port=55447;Database=postgres;Username=postgres' \
  python3 tests/receiver-continuity-process/qualify.py
```

The driver builds the probe, creates a random synthetic database through the existing Telegram fixture, and starts two independent .NET OS processes competing for its expired lease. The probe supplies a controlled UTC clock advanced by 61 seconds to expire the old lease without sleeping. Exactly one must acquire the next epoch and retain the confirmed cursor. Another process attempts renewal with the previous owner/epoch and must fail. A new process then runs an empty simulated poll through the real update processor and complete audience policy with a fake Bot API. It verifies the existing generation, grant, enabled job and occurrence fence, and closure of old execution payloads. The driver drops only its generated `domusmind_t_<uuid>` database in `finally`.

This never uses a real bot credential, Telegram polling or message delivery. It demonstrates database/process boundaries, not household-device acceptance or a production rollout. Revocation, outsider, changed destination, stale evidence, prior pause and concurrent revocation are covered by `TelegramReceiverRecoveryPostgreSqlTests` against the same disposable database.
