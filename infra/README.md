# Development infrastructure

[`keycloak-dev/`](keycloak-dev/) contains the disposable development realm used by Aspire and the BFF browser journey. Self-hosted deployment configuration remains under [`deploy/`](../deploy/).

The [Yaker development integration](../docs/integrations/yaker-development.md) uses a separate Keycloak realm and the disposable Yaker API on Bastion. Its deployment definition lives in `infra.homelab` and its machine credentials stay in the private runtime directory.
