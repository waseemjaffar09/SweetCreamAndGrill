# Customer menu and customization — Phase 02 (24O.2)

**Phase 06:** [TC-086–115 prerequisites and expected evidence](E2E-PHASE-06.md). Confirm the live database, capture the complete nonsecret configuration and establish safe restoration before changing settings. Use separate authorized role contexts.

Phase 05 follow-up: use accessible form labels for dynamic controls. Prioritize remaining coupon/group cleanup, approved demo photographs, independent populated basket, restricted role sessions and product editor viewport checks; see the expanded scenario ledger.

Phase 05: exercise normal sidebar transitions separately from hard reloads. Wait for the catalogue table, not just its heading, before counting records. Keep mutation and cleanup limited to uniquely named QA rows on the verified development target.

For Phase 05, check that the Angular HTTPS listener is reachable before opening the two MCP contexts. The existing `artifacts/e2e/phase-05/preflight.cjs` uses the workspace registration over stdio.

Phase 05 resume gate: verify the browser runner is callable in the current session, reconfirm the running API's isolated database, and establish separate browser contexts before collecting new acceptance evidence. A previously registered runner or a prior public baseline is insufficient.

**Phase 05:** [Admin catalogue management, TC-058–085](E2E-PHASE-05.md). Require owner-authorized Admin and independent customer contexts before any catalogue writes. Use only uniquely named QA records and the managed-image workflow; retain IDs for authorized cleanup.

**Phase 04:** [Authentication and account acceptance, TC-036–057](E2E-PHASE-04.md). Use separate contexts for guest, customer, staff and administrator. Manual privileged login only in the browser; wait for quota recovery instead of disabling lockout or throttling. Verify role denial with backend statuses, not only UI guards.

**Phase 03:** [TC-012–035 preconditions, acceptance criteria, evidence and outstanding cases](E2E-PHASE-03.md). Resume on the rebuilt development API with an isolated guest; confirm saved collection after reload before attempting checkout. Use development cash only; verify SQL read-only and preserve the resulting order references.

Use the existing Angular dev server, ASP.NET Core Debug API and its development LocalDB. Run the registered Playwright MCP server over stdio with isolated Chrome; no mocked responses, unit tests, checkout, SQL writes, credentials or other customers' baskets. Desktop 1440×900, mobile 390×844. A process-local exception for the untrusted localhost certificate is allowed for this origin only, not a change to the saved server or system trust.

| ID | Action and acceptance criterion |
|---|---|
| TC-001 | Open `/menu`. Find the banner, restaurant details, opening status, loaded photos/fallbacks and categories. Inspect console and network failures. |
| TC-002 | Visit every published menu tab; verify corresponding products/categories. Click different categories and verify scroll and selected marker. |
| TC-003 | Search Burger, Pizza and an unmatched string. Check results, empty state, one focus indicator and restoration on clear. |
| TC-004 | Open a simple item; change quantity; compare preview, basket response, count and subtotal. |
| TC-005 | Open Double Smash Burger; inspect group constraints; choose extras and verify returned prices and selections. |
| TC-006 | Change pizza size, crust, toppings and quantity; verify required selection and maximum, preview and server line total. |
| TC-007 | Change a published milkshake's size and extras; add and verify the resulting line. |
| TC-008 | Check unavailable products, variants and modifiers in the published data. Never modify availability to manufacture coverage. |
| TC-009 | Compare the guest basket response, header, sidebar and lines; reload in the same guest context and compare again. |
| TC-010 | Inspect desktop layout, search focus, sidebar and dialog geometry, and capture screenshots. |
| TC-011 | Inspect mobile layout, navigation, dialog, touch targets, basket bar and horizontal overflow. |

See [execution](E2E-EXECUTION-REPORT.md) and [defects](E2E-DEFECT-REPORT.md). Browser driver and observations: `artifacts/e2e/phase-02/`; screenshots: `artifacts/e2e/screenshots/phase-02/`. Keep a fresh isolated basket per run; do not infer coverage from compilation or retry uncertain writes automatically.
