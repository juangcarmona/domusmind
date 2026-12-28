<!-- pdac-scope: none reason="Engineering capability for developers; no product behaviour." -->

## ADDED Requirements

### Requirement: One command starts every program

A clean checkout SHALL start the web app, the core, the agents host, PostgreSQL with one database per program and the model endpoint with one command, using only development credentials generated for that start. The Aspire dashboard SHALL show each program's health, logs and traces.

#### Scenario: Programs are healthy

- **WHEN** the AppHost is started with Docker available
- **THEN** each program resource reaches the healthy state and appears in the dashboard with logs and traces

#### Scenario: Databases are separate

- **WHEN** the agents role connects to the core database, or the core role to the agents database
- **THEN** the connection is refused

#### Scenario: Core database has vectors

- **WHEN** the core role runs a vector distance query
- **THEN** the `vector` extension answers

### Requirement: Development never reaches production Telegram

A development start SHALL NOT receive Telegram updates, call Telegram, hold a bot token, or change any production route.

#### Scenario: Receiver refuses in Development

- **WHEN** Telegram is enabled by configuration in the Development environment without the explicit development switch
- **THEN** no worker calls Telegram

#### Scenario: AppHost carries no bot configuration

- **WHEN** the AppHost model is inspected
- **THEN** no resource has a bot token, a webhook or a tunnel, and every project has Telegram disabled
