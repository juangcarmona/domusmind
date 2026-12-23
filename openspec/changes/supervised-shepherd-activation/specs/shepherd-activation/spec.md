<!-- pdac-scope: cited -->
## ADDED Requirements

### Requirement: Official household zone
The system SHALL persist an explicitly chosen IANA timezone through the existing
manager-authorized household settings flow and expose that authority to the
selected-child agenda integration. Older clients SHALL preserve a configured value.
<!-- pdac:cite id="FR-FAMILY-HOUSEHOLD-SETTINGS" digest="sha256:ae4b074c5e1ae97ed49ecc804058628b374420f9d4a476a0bbb04c29be37b497" -->

#### Scenario: Manager chooses a zone
- GIVEN a current adult household manager
- WHEN they save a supported IANA timezone
- THEN the persisted settings and authorized grant projection report that value
- AND a non-manager cannot change it

#### Scenario: Zone remains unset
- GIVEN no official household zone has been configured
- WHEN the integration reads its grant metadata
- THEN the source reports an unset value
- AND no server, device or connector default is substituted

### Requirement: Private selected-child enrollment
The system SHALL obtain the actual household and selected-child grant through
current adult authorization without a browser JSON export or human credential
in Herd. The bearer metadata endpoint SHALL admit only the registered agenda-only
Herd grant, with current adult and selected-child membership.
<!-- pdac:cite id="FR-SHEPHERD-CHILD-AGENDA" digest="sha256:c9b0e44ce26c39fac45aeb6e2cc6679eb1c4e762e20baa7de253c84c438350ff" -->

#### Scenario: Consent without pre-shared family identifiers
- GIVEN the adult authenticates directly with DomusMind
- WHEN the registered Herd client requests agenda consent without a household ID
- THEN DomusMind resolves the adult's existing household
- AND the adult explicitly chooses the children before access is issued

#### Scenario: Revoked grant has no metadata or agenda access
- GIVEN the adult revokes the exact selected-child grant
- WHEN that bearer requests grant metadata or agenda access again
- THEN the system denies both without family payload
- AND broader read and write scopes remain unavailable to the Herd client
