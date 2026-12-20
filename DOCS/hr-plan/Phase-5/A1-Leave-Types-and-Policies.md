# P5-A1: Leave types and policies

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P4-A1 |
| Step | S1: My HR (section 7) |
| Branch | `feature/hr-s1` |
| Screens | ش19 |
| Sources | SRS FR-LV-01; UI/UX section 12 |

Read `00-General-Plan.md` first.

## Goal

Leave types are configured per country with their rules, effective-dated, with an impact review before changes.

## Scope

1. **LeaveType:** names in both languages, description, active. **LeavePolicy** (per type and country, effective-dated; an employee gets the policies of their branch's country, P3-A1): paid percentage, maximum days, accrual method (yearly, monthly, by service years, per case), carry-forward limit and expiry, eligibility (service years, gender, religion when needed, after probation), document required, minimum notice days, counting (working or calendar days), negative balance allowed, half day allowed, reserve pending requests from the available balance (setting).
2. Seeded from both country templates (P1-A10), marked as examples until HR confirms the values.
3. **Impact review** `POST Leave/PreviewPolicyChange`: employees and balances affected; how balances are recalculated is a business decision (setting), never silent.
4. **Eligibility** `GET Leave/GetMyLeaveTypes`: types the employee may request, and the reason for the ones they may not (or hidden, by setting).
5. **Endpoints** (`HrLeaveType.Manage`): `GET Leave/GetLeaveTypes`, `POST Leave/SaveLeaveType`, `POST Leave/SaveLeavePolicy`, `POST Leave/PreviewPolicyChange`.

## Checks

- [ ] A policy change is effective-dated: a request before the date keeps the old rule.
- [ ] A female-only type is not offered to a male employee, with the reason.
- [ ] An employee of the Riyadh branch gets the Saudi policy and one of the Cairo branch the Egyptian policy, inside the same company.
- [ ] A policy change shows its impact before saving.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
