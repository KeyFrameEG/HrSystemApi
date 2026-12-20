# P13-A3: Offers and conversion to employee

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P13-A2 |
| Step | S19: Offers (section 7) |
| Branch | `feature/hr-s19` |
| Screens | ش47 |
| Sources | SRS FR-REC-03; UI/UX section 25 |

Read `00-General-Plan.md` first.

## Goal

An accepted offer becomes an employee through the normal creation flow, without duplicates.

## Scope

1. **Offer:** candidate, position, manager, location, start date, contract type, salary and benefits (with `HrPackage.View`), validity, template (Arabic or English, P3-A9), status (issued, accepted, rejected, expired, revised).
2. **Convert** `POST Recruitment/ConvertToEmployee`: opens the P3-A2 review with the candidate data, checks for an existing user or file, keeps the recruitment history, and starts the onboarding checklist.
3. An accepted offer is never an active employee before the hiring step is completed.

## Checks

- [ ] Converting a candidate who was an employee before uses rehire, not a new file.
- [ ] Conversion creates one employee and one checklist.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
