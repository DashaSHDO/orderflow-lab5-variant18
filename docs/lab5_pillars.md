# Lab 5 — variant 18: test-suite evaluation

## Variant policy

`Policy.Loyalty` selects the policy for `ORDERFLOW_VARIANT=18`: `PointsStep = 25`, `VipMultiplier = 3`, `MaxPoints = 1000`. The loyalty tests use this central policy so changing the active variant does not leave stale numeric assumptions in the tests. Basket quantities are 1–100 inclusive; all VAT implementations are checked against the shared contract `0 ≤ VAT ≤ taxable` for zero, typical, and high values.

## Four dimensions for reviewing suites

| Suite | Requirement relevance | Observable behavior | Independence and stability | Fault sensitivity |
|---|---|---|---|---|
| A — structural | Low: several assertions bind to private names or implementation text | Mixed: one user-visible quote, one exact error message | Low: reflection, source-file lookup, locale-dependent `ToString` | Low: isolated probes show it misses behavior changes and fails on a decimal-comma locale |
| B — quick examples | Medium: hand-picked expected quote examples | High: asserts quote/API results | Medium: mostly independent API examples, but little boundary depth | Low: mutation run scored 7.69%; few defects are distinguished by its examples |
| C — scenario suite | High: end-to-end order and quote scenarios | High: checks API response and statuses | Medium: host and seeded data are shared; tests are slower | Medium: mutation run scored 29.91%; catches more behavior than A/B |
| Domain — focused tests | High: direct rules, boundaries, Basket/VAT/Loyalty contracts | High: checks returned values, exceptions and state invariants | High: unit-level, deterministic theory rows | High compared with other suites: 62.39%; still leaves uncovered or equivalent mutants |

A high mutation score is evidence about the tested mutations, not proof that a suite is complete. Current runs use the same production Domain assembly and one selected test project at a time. The baseline runs use the 1.4 starting commit. The baseline numbers are recorded in the report from their own run logs; comparisons should be read as change in mutation detection, not as an absolute quality grade.

## Sixteen cell explanations

1. **A × relevance:** Direct reflection into `CodeMatches` and `BonusFor`, plus searching source text for the parcel formula, couples the suite to implementation details. Rename or refactor can break tests while preserving behavior.
2. **A × observability:** The quote example observes all seven output fields, but the original exact `Quote.ToString()` assertion also captured formatting culture. It was rewritten to assert fields independently.
3. **A × independence:** Reflection and reading source relative to the test file assume repository layout and private method names; these are fragile test dependencies.
4. **A × fault sensitivity:** Final Stryker score is 16.67%. Directly exercised cases kill some quote mutations, while many source branches remain outside this suite.
5. **B × relevance:** Suite B contains concise expected-result examples; these support customer behavior but cover only a narrow set of inputs and policy edges.
6. **B × observability:** Assertions on subtotal, discount, shipping, points and total make failures understandable and user-facing.
7. **B × independence:** API clients use isolated in-memory hosts per test class, but seeded customer data and the web stack remain dependencies.
8. **B × fault sensitivity:** Final score 7.69% indicates the sample quotes do not distinguish most generated mutants. Its green result alone was not enough to establish regression strength.
9. **C × relevance:** Scenario tests exercise end-to-end quoting, promo eligibility, VIP behavior, parceling, empty baskets and invalid product/quantity requests.
10. **C × observability:** They assert HTTP status and response fields rather than private implementation details.
11. **C × independence:** Each scenario obtains a test client and uses seeded application data; shared hosting and startup explain higher runtime than unit tests.
12. **C × fault sensitivity:** Final score 29.91% is materially higher than A/B but still leaves many Domain mutations alive or uncovered.
13. **Domain × relevance:** Policy tables and direct Basket/VAT/Loyalty contract tests address the lab rules, including the variant 18 point step, multiplier and cap.
14. **Domain × observability:** Returned values, exception types/messages where part of the contract, and post-mutation basket state are asserted directly.
15. **Domain × independence:** Domain tests avoid HTTP/database startup; one test case per `MemberData` row makes VAT failures traceable and removes hidden loops.
16. **Domain × fault sensitivity:** Final score 62.39% is the strongest suite result; surviving mutants need triage for missing assertions, equivalent behavior, or code outside this lab's tested rules.

## Decisions and rewritten example

Keep Suite C for integration regression, keep Suite B as readable examples, and reduce Suite A's dependence on private helpers and formatting. For targeted policy coverage, prefer Domain tests with explicit input rows, boundary values and expected outputs. Avoid assertions on exact source text or generated record formatting unless those are public contract requirements.

The rewritten Suite A quote test asserts each quote component separately: subtotal 1200, discount 180, net 1020, one parcel, shipping 50, VAT 214, total 1284. This preserves the business checks while avoiding dependence on the current culture's decimal separator.
