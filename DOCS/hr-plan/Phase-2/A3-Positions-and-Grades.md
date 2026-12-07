# P2-A3: Positions and grades

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P2-A2 |
| Branch | `feature/hr-p2` |
| Screens | ش14 |
| Sources | SRS FR-ORG-02, FR-ORG-03, UI/UX section 10 |

Read `00-General-Plan.md` first.

## Goal

Positions with headcount budgets and grades with salary bands exist.

## Scope

1. **Grade:** code, name, minimum, midpoint, maximum, in the system currency (P1-A10); once a band exists, `General.Currency` refuses a change, so no amount ever changes its meaning. Bands must rise (min <= mid <= max). The bands are returned only with `HrPackage.View` (restricted data, UI/UX section 10).
2. **Position:** titles in both languages, department, grade, suggested role (a role id, which never gives financial access by itself), approved headcount, active.
3. **Headcount:** the list returns approved, current (filled), and vacant counts (current is zero until Phase 3). Going over the approved number is a warning or a block by setting (`Org.HeadcountOverflow`).
4. **Endpoints** under `Org`: `GetPositions`, `AddPosition`, `EditPosition`, `SetPositionActive`, `GetGrades`, `SaveGrade`.

## Checks

- [ ] Bands out of order are refused.
- [ ] A user without `HrPackage.View` gets grades without bands.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
