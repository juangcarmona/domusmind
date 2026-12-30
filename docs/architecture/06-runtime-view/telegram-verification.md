---
title: How Telegram is verified
description: The tests that prove the Telegram behaviour of the product model and its technical boundaries.
---

# How Telegram is verified

The Structured Behaviours of the product model say what must happen. A test that proves one cites it in a `*.citations.yml` file beside the test, and `npm run verify:product` checks those citations. This page does not repeat them. It names the tests of the technical boundaries that the product model does not describe.

All of them use synthetic people and a simulated Telegram. The database tests run on a real PostgreSQL. They do not prove the reception on a phone or the audience of a real group; [#401](https://github.com/juangcarmona/domusmind/issues/401) covers that.

| Boundary | Tests |
| --- | --- |
| Individual proof of identity, competing use of a challenge, access lost during a remote check | [`TelegramPairingPostgreSqlTests`](../../../tests/backend/DomusMind.Infrastructure.Tests/Telegram/TelegramPairingPostgreSqlTests.cs) |
| Wire format of the Bot API, numeric limits, failures without credentials | [`TelegramBotApiTests`](../../../tests/backend/DomusMind.Infrastructure.Tests/Telegram/TelegramBotApiTests.cs) |
| Mentions in UTF-16, excluded kinds of message, no storage of ordinary messages by the receiver | [`TelegramIngressPrivacyTests`](../../../tests/backend/DomusMind.Infrastructure.Tests/Telegram/TelegramIngressPrivacyTests.cs) |
| One receiver at a time, cursor and proof in one transaction, duplicate updates | [`TelegramIngressPostgreSqlTests`](../../../tests/backend/DomusMind.Infrastructure.Tests/Telegram/TelegramIngressPostgreSqlTests.cs) |
| Webhook and consumer conflicts | [`TelegramReceiverConflictTests`](../../../tests/backend/DomusMind.Infrastructure.Tests/Telegram/TelegramReceiverConflictTests.cs) |
| Audience and authority checked again around each read and send, competing claims, partial and uncertain results | [`TelegramReadAnswerPostgreSqlTests`](../../../tests/backend/DomusMind.Infrastructure.Tests/Telegram/TelegramReadAnswerPostgreSqlTests.cs), [`TelegramAnswerReliabilityTests`](../../../tests/backend/DomusMind.Infrastructure.Tests/Telegram/TelegramAnswerReliabilityTests.cs) |
| The single decision of a manager, its withdrawal and the migration of earlier permissions | [`TelegramReadGrantPostgreSqlTests`](../../../tests/backend/DomusMind.Infrastructure.Tests/Telegram/TelegramReadGrantPostgreSqlTests.cs), [`TelegramOneDecisionMigrationPostgreSqlTests`](../../../tests/backend/DomusMind.Infrastructure.Tests/Telegram/TelegramOneDecisionMigrationPostgreSqlTests.cs) |
| Clock changes, quiet hours, the 30-minute limit and one summary for each day | [`TelegramPublicationTimingTests`](../../../tests/backend/DomusMind.Application.Tests/Chats/TelegramPublicationTimingTests.cs), [`TelegramPublicationPostgreSqlTests`](../../../tests/backend/DomusMind.Infrastructure.Tests/Telegram/TelegramPublicationPostgreSqlTests.cs), [`TelegramAgendaOccurrencesPostgreSqlTests`](../../../tests/backend/DomusMind.Infrastructure.Tests/Telegram/TelegramAgendaOccurrencesPostgreSqlTests.cs) |
| Recovery after a restart or an outage | [`TelegramReceiverRecoveryPostgreSqlTests`](../../../tests/backend/DomusMind.Infrastructure.Tests/Telegram/TelegramReceiverRecoveryPostgreSqlTests.cs), [`TelegramPowerRecoveryPostgreSqlTests`](../../../tests/backend/DomusMind.Infrastructure.Tests/Telegram/TelegramPowerRecoveryPostgreSqlTests.cs) |
| Splitting of long texts | [`TelegramQuestionAndPartsTests`](../../../tests/backend/DomusMind.Infrastructure.Tests/Telegram/TelegramQuestionAndPartsTests.cs) |
| Period of a question about tasks | [`TelegramTemporalQualificationTests`](../../../tests/backend/DomusMind.Infrastructure.Tests/Telegram/TelegramTemporalQualificationTests.cs) |

<!-- pdac:cite id="QR-TELEGRAM-PRIVACY" digest="sha256:a75b2ee0864b6cf41458e839aa4792ab3934ef986311effa85c3120727ba2dba" -->
