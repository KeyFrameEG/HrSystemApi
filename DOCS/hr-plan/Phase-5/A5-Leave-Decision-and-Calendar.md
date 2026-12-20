# P5-A5: Leave decision, task coverage setting, team calendar

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P5-A4 |
| Step | S3: Leave request (section 7) |
| Branch | `feature/hr-s3` |
| Screens | ش22, ش24 (طلب إجازة) |
| Sources | SRS FR-LV-05, 06; UI/UX section 14 |

Read `00-General-Plan.md` first.

## Goal

Approving a leave updates the balance once and the calendar; the coverage rule follows the HR setting.

## Scope

1. **Decision view** for leave: employee, period, type, balance and expected effect, delegate, path, and the task coverage section (filled by P15-A3).
2. **Coverage setting** (`Leave.TaskCoverage`): warning only, approve with a recorded reason, or required (every task needs a new owner). Both behaviours are built.
3. **On final approval:** the used entry is written once; the pending entry is removed; a resubmission never repeats the effect.
4. **Team calendar** `POST Leave/GetCalendar`: monthly, weekly, list; filters sector, department, team, period; name, period, status (pending vs approved by text and symbol); no reason or document; all overlapping leaves shown.
5. Notifications: approved and rejected to the employee; approved to the delegate.

## Checks

- [ ] Approval writes one used entry; a second approval call changes nothing.
- [ ] The calendar of a manager shows only their scope, without reasons.
- [ ] Each coverage setting behaves as described.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
