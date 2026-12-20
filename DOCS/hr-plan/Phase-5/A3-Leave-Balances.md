# P5-A3: Leave balances, accrual, carry-forward, adjustments

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P5-A2 |
| Step | S1: My HR (section 7) |
| Branch | `feature/hr-s1` |
| Screens | ش20 |
| Sources | SRS FR-LV-02; UI/UX section 12 |

Read `00-General-Plan.md` first.

## Goal

Each balance shows where it comes from, is accrued by a job, and changes manually only with a reason.

## Scope

1. **LeaveBalance** per employee, type, year; **LeaveBalanceEntry** for every movement: opening, carried forward (with expiry), accrued, used (linked to the leave), pending (separate), adjustment (reason, user, date, attachment), expired carry-forward.
2. **Available** = opening + carried + accrued - used + adjustments, minus pending only if the policy reserves them; the response says whether pending is included.
3. **Accrual job** (daily or monthly by policy) and **year-end job** (carry forward up to the limit, expire the rest by setting). Never removes carried days silently: each change is an entry.
4. **Adjust** `POST Leave/AdjustBalance` (`HrLeave.AdjustBalance`): employee, type, period, value, effective date, reason (required), attachment; before and after in the response. An employee cannot adjust their own balance.
5. **Read** `POST Leave/GetBalance` (employee within scope, type, year) with the entries.
6. A new employee without an opening balance shows "under review".

## Checks

- [ ] Accrual for a monthly policy gives the expected value after N months.
- [ ] Year-end carries forward up to the limit and records the expiry.
- [ ] Every adjustment needs a reason and appears in the entries and the audit log.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
