# Impact review required before apply

Structural validation passed with zero errors. The current draft has 15 unaccounted impact warnings plus four inherited low-confidence model warnings. They are not exemptions or evidence of semantic consistency. [#444](https://github.com/juangcarmona/domusmind/issues/444) must reconcile the affected contexts, legacy Inbox/Chats/Telegram use cases, rules/lifecycles and roadmap constraints before owner approval/apply.

```text
warning PRODUCT029 docs/product/changes/active/chg-platform-consolidation/change.md [CHG-PLATFORM-CONSOLIDATION]: existing applies-to impact from CON-PRODUCT-CURRENT-SCOPE is not accounted for (applies-to -> CON-PRODUCT-CURRENT-SCOPE)
warning PRODUCT029 docs/product/changes/active/chg-platform-consolidation/change.md [BC-CALENDAR]: existing applies-to impact from CON-PRODUCT-HOUSEHOLD-FIRST is not accounted for (applies-to -> CON-PRODUCT-HOUSEHOLD-FIRST)
warning PRODUCT029 docs/product/changes/active/chg-platform-consolidation/change.md [BC-FAMILY]: existing applies-to impact from CON-PRODUCT-HOUSEHOLD-FIRST is not accounted for (applies-to -> CON-PRODUCT-HOUSEHOLD-FIRST)
warning PRODUCT029 docs/product/changes/active/chg-platform-consolidation/change.md [BC-HOUSEHOLD-ASSETS]: existing applies-to impact from CON-PRODUCT-HOUSEHOLD-FIRST is not accounted for (applies-to -> CON-PRODUCT-HOUSEHOLD-FIRST)
warning PRODUCT029 docs/product/changes/active/chg-platform-consolidation/change.md [BC-LISTS]: existing applies-to impact from CON-PRODUCT-HOUSEHOLD-FIRST is not accounted for (applies-to -> CON-PRODUCT-HOUSEHOLD-FIRST)
warning PRODUCT029 docs/product/changes/active/chg-platform-consolidation/change.md [BC-MEAL-PLANNING]: existing applies-to impact from CON-PRODUCT-HOUSEHOLD-FIRST is not accounted for (applies-to -> CON-PRODUCT-HOUSEHOLD-FIRST)
warning PRODUCT029 docs/product/changes/active/chg-platform-consolidation/change.md [BC-RESPONSIBILITIES]: existing applies-to impact from CON-PRODUCT-HOUSEHOLD-FIRST is not accounted for (applies-to -> CON-PRODUCT-HOUSEHOLD-FIRST)
warning PRODUCT029 docs/product/changes/active/chg-platform-consolidation/change.md [BC-TASKS]: existing applies-to impact from CON-PRODUCT-HOUSEHOLD-FIRST is not accounted for (applies-to -> CON-PRODUCT-HOUSEHOLD-FIRST)
warning PRODUCT029 docs/product/changes/active/chg-platform-consolidation/change.md [BC-CALENDAR]: existing applies-to impact from CON-PRODUCT-NO-MAGIC-AUTOMATION is not accounted for (applies-to -> CON-PRODUCT-NO-MAGIC-AUTOMATION)
warning PRODUCT029 docs/product/changes/active/chg-platform-consolidation/change.md [BC-CHATS]: existing applies-to impact from CON-PRODUCT-NO-MAGIC-AUTOMATION is not accounted for (applies-to -> CON-PRODUCT-NO-MAGIC-AUTOMATION)
warning PRODUCT029 docs/product/changes/active/chg-platform-consolidation/change.md [BC-FAMILY]: existing applies-to impact from CON-PRODUCT-NO-MAGIC-AUTOMATION is not accounted for (applies-to -> CON-PRODUCT-NO-MAGIC-AUTOMATION)
warning PRODUCT029 docs/product/changes/active/chg-platform-consolidation/change.md [BC-LISTS]: existing applies-to impact from CON-PRODUCT-NO-MAGIC-AUTOMATION is not accounted for (applies-to -> CON-PRODUCT-NO-MAGIC-AUTOMATION)
warning PRODUCT029 docs/product/changes/active/chg-platform-consolidation/change.md [BC-MEAL-PLANNING]: existing applies-to impact from CON-PRODUCT-NO-MAGIC-AUTOMATION is not accounted for (applies-to -> CON-PRODUCT-NO-MAGIC-AUTOMATION)
warning PRODUCT029 docs/product/changes/active/chg-platform-consolidation/change.md [BC-RESPONSIBILITIES]: existing applies-to impact from CON-PRODUCT-NO-MAGIC-AUTOMATION is not accounted for (applies-to -> CON-PRODUCT-NO-MAGIC-AUTOMATION)
warning PRODUCT029 docs/product/changes/active/chg-platform-consolidation/change.md [BC-TASKS]: existing applies-to impact from CON-PRODUCT-NO-MAGIC-AUTOMATION is not accounted for (applies-to -> CON-PRODUCT-NO-MAGIC-AUTOMATION)
```

The thirteen previous overlays remain in the superseded archive and the immutable source map. Retain their useful proposed states when reconciling the unified baseline; do not treat archiving as feature deletion or acceptance of every old future idea.
