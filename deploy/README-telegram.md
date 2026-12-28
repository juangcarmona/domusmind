# Telegram operator runbook

This opt-in overlay augments the existing installation. It adds no bot service, database, model, webhook or public port. Read the [accepted placement and handover](../docs/architecture/07-deployment-view/README.md#proposed-telegram-placement-and-cutover) first. Settings, source verification, installed health, Telegram acceptance and human/device receipt are separate facts.

For the supervised deterministic Agenda pilot, use the [isolated rehearsal and receipt checklist](README-telegram-agenda-pilot.md).

## Prepare a reviewable installation

1. Bind the rollout to `juangcarmona/domusmind`, repository ID `1176806574`, the reviewed main revision and its published GHCR image digest. Verify the image's `org.opencontainers.image.revision`; never substitute `edge` or `latest`.
2. Record current app/database identity, health, port, mounts and resource use. Make a fresh protected backup of the existing Compose/configuration, stable Data Protection keys and PostgreSQL. Preserve the previous image. Do not print resolved Compose JSON or `.env` values.
3. Restore the backup into a disposable PostgreSQL instance and run the candidate image on an internal Docker network with Telegram disabled. Block external traffic and do not mount production keys or credentials into the clone. Qualify migrations, health, retained household rows and unchanged provider configuration; do not infer private facts from the backup.
4. Provision the existing bot credential directly into the operator's protected runtime secret facility. Do not copy Herd's configuration file. Use a directory mode of `0700` and file mode `0600` or tighter, with ownership readable by the inspected image user. No token belongs in Git, chat, shell arguments, environment values, telemetry or delivery records.
5. Copy `telegram.env.example` into the protected installation directory and fill the exact image digest, reachable application base URL and token-file path. A suggested numeric group ID only prefills Settings. Review RAM headroom: the default is 1 GiB, with an equal RAM-plus-swap limit. Keep core limits zero and both .NET automatic dump settings disabled.
6. Resolve the existing base file and this overlay without replacing the base installation. Preserve its authentication, provider route, Data Protection mount, app port and database identity. Validate the resolved JSON through the redacting checker:

```bash
docker compose --env-file .env --env-file telegram.env \
  -f docker-compose.yml -f telegram.override.yml config --format json \
  | node /path/to/checkout/scripts/check-telegram-compose.mjs
```

The checker prints only a fixed success/failure category. Its tests run in Lighthouse foundation verification. It does not prove token-file filesystem permissions, bot capability, user consent or runtime health.

## Transfer ingress and activate

1. Finish or stop the existing Herd interactive pairing poll for this bot. Preserve Herd's send-only configuration and missions. Do not run that pairing poll after DomusMind owns ingress. Verify no webhook or competing consumer exists; never delete a webhook or drop pending updates automatically.
2. Change only the protected operator flag to `TELEGRAM_ENABLED=true`, revalidate and replace only the app service with `up -d --no-deps domusmind`. Leave PostgreSQL and unrelated host services running. No pairing, identity, read grant or enabled job is created by deployment.
3. Inspect the running image/revision, mounted secret permissions, core/minidump settings, cgroup memory and swap limits, HTTP health and fresh polling lease/epoch. Only inspect redacted control metadata; never dump update bodies, transient executions, prompts or raw outbound URLs. A 409/webhook conflict stops the receiver for operator reconciliation.
4. Open `/settings?tab=telegram` through the real private-network app address. The owner chooses the private group and grants the bot minimum administrator status. Each person signs in and posts/confirms their own one-use command. The manager verifies the complete audience, issues a scoped/expiring read permission, and separately enables any desired job. No operator DB edit, fabricated session or inherited Herd identity substitutes for these steps.
5. Qualify an actual eligible Spanish mention, ordinary-message rejection, audience/revocation pause, explicitly enabled publication and continued Herd sending under the correct authority. Confirmed means accepted by Telegram; a person must separately confirm device receipt. Direct reads and DailyAgenda need no model. Preserve the saved assistant route; a configured target is not evidence that inference is reachable.

## Retention, recovery and rollback

Transient invocation/result ciphertext lives on `telegram_executions`; ordered part metadata lives on `telegram_delivery_parts`. Exclude both tables' data from logical household exports. Preserve active `telegram_streams` and `telegram_publication_jobs` replay controls. Process-only body keys never enter Data Protection or backups. Physical backup ciphertext becomes unrecoverable after its owning keys disappear.

Terminal completion erases bodies/keys. Absolute body expiry is 24 hours, execution metadata 30 days, and associated revoked configuration/audit 90 days. The minutely sweep is physical cleanup, not permission to use expired data. Active replay fences survive metadata expiry.

A restore or receiver restart starts a new epoch, pauses audience assurance and closes old unknown work. Lost production is never regenerated; unacknowledged sends become uncertain and are never automatically resent. Reconcile the complete audience and issue current grants/enablement before disclosure resumes. Never restore old queues or silently re-enable jobs from backup.

For rollback, pause jobs/pairing when authenticated controls are available, disable the operator flag and stop the app's receiver before changing ownership. Preserve the fresh backup and current diagnostics. Revert to the recorded image only after checking schema compatibility; restore the database only within a controlled outage that cannot overwrite new household writes. Retain the unchanged Data Protection keys and provider configuration. Do not restart Herd pairing until DomusMind has relinquished ingress.
