<!-- pdac-scope: none reason="Deployment trust boundary; the product model states no network rule." -->

## ADDED Requirements

### Requirement: Forwarded headers are trusted from named addresses only

The maintained Compose stack SHALL give the agents host a fixed address and the network a fixed gateway, and the core SHALL accept forwarded scheme, host and client address only from those two addresses and from proxies the operator lists. No other container on the Compose network SHALL be trusted.

#### Scenario: Agents host and local proxy

- **WHEN** the stack starts from the packaged files
- **THEN** the agents host reaches the Production core through its forwarded origin and a request from the host through the published port, seen as the gateway, is accepted with its forwarded origin

#### Scenario: Another container on the network

- **WHEN** a container on the Compose network other than the agents host sends `X-Forwarded-Proto: https` and the public host to the core
- **THEN** the core ignores the headers and answers 421

#### Scenario: Changed subnet

- **WHEN** the operator sets `DOMUSMIND_SUBNET` to another network
- **THEN** the gateway and the agents host address are set inside it and the core trusts those addresses
