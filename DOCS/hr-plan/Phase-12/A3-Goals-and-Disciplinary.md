# P12-A3: Goals and disciplinary actions

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P12-A2 |
| Step | S16: Appraisal (section 7) |
| Branch | `feature/hr-s16` |
| Screens | ش44 (الأهداف والإنذارات) |
| Sources | SRS FR-PRF-04, 06; UI/UX section 24 |

Read `00-General-Plan.md` first.

## Goal

Individual goals and disciplinary actions are recorded, confidential, and linked to letters.

## Scope

1. **Goals:** employee, title, measure, weight, due date, status, result, optional link to a project (local project, Done project after integration).
2. **Disciplinary action:** employee, type (warning and others from a lookup), date, reason, letter (P3-A9 warning template), confidential (not in the calendar or general lists), visible to HR and the line manager by setting.
3. Timing between phase 2 and 3 is a pending decision; the part can be moved without changing others.

## Rules

- Disciplinary records were added to the prototype after the review (section 12 of the general plan): employee file, tab "إنذارات وجزاءات". Goals stay a later improvement in the prototype and the UI/UX BA; the SRS lists them.

## Checks

- [ ] A disciplinary action is not visible in team views or general lists.
- [ ] Goals with weights feed the goals section of the appraisal.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
