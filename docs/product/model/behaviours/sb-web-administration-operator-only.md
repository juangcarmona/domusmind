---
id: SB-WEB-ADMINISTRATION-OPERATOR-ONLY
type: structured-behaviour
title: "Only the operator finds Administration"
status: active
illustrates:
  - UC-WEB-ADMINISTER-INSTALLATION
given:
  - "a household manager who is not the platform operator"
when: "they open the account menu, and then the address of Administration"
then:
  - "the menu shows My account, Family settings and About, but not Administration"
  - "the address does not open Administration"
---

## Intent

Nobody sees sections that they cannot use.

## Boundaries

Being a manager gives no authority over the installation, and being the operator gives none over the household.
