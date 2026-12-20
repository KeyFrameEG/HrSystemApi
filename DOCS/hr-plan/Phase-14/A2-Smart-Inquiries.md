# P14-A2: Smart inquiries

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P14-A1 |
| Step | S21: Smart inquiries (section 7) |
| Branch | `feature/hr-s21` |
| Screens | ش49 |
| Sources | SRS FR-RPT-04, SEC-06; UI/UX section 26 |

Read `00-General-Plan.md` first.

## Goal

Users ask questions in natural language and get answers within their permissions, with a link to an allowed report.

## Scope

1. `POST Inquiries/Ask` (`HrAi.Use`, and the feature enabled in settings): the answer shows period, scope, data date, and a link to an allowed report; ambiguous questions ask for a period or team; "not enough data" when needed.
2. The provider gets only data the user may see, with sensitive fields removed unless the user is allowed and the company enabled it (SEC-06).
3. No financial or job decision is executed from an answer.
4. Provider choice and cost are decided later with Eng. Zaro (decision 2026-12-06); this is the last phase and the part waits for that decision.

## Checks

- [ ] A question about salaries from a user without the permission returns no salary data.
- [ ] Disabling the feature returns 404.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
