# P13-A1: Requisitions

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P4-A1 |
| Step | S17: Requisitions (section 7) |
| Branch | `feature/hr-s17` |
| Screens | ش45 |
| Sources | SRS FR-REC-01; UI/UX section 25 |

Read `00-General-Plan.md` first.

## Goal

Managers request hiring against the approved headcount, through approval.

## Scope

1. **Requisition:** department, position, count, employment type, location, target date, reason; shows approved, current, and after-hiring headcount before sending; over the budget warns or blocks by setting.
2. Runs the requisition workflow; on approval HR opens the vacancy (P13-A2).
3. **Endpoints:** `POST Recruitment/GetRequisitions`, `POST Recruitment/SaveRequisition`, `POST Recruitment/SubmitRequisition`.

## Checks

- [ ] Over-budget behaviour follows the setting.
- [ ] An approved requisition can open a vacancy.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
