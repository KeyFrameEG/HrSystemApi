# P5-A4: Leave request

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P5-A3 |
| Step | S3: Leave request (section 7) |
| Branch | `feature/hr-s3` |
| Screens | ش21 |
| Sources | SRS FR-LV-03, 04, BR-02, BR-03; UI/UX section 13; scenario 2 |

Read `00-General-Plan.md` first.

## Goal

An employee requests leave and sees the exact days, the balance before and after, the delegate, and the approval path before sending.

## Scope

1. **Calculate** `POST Leave/Calculate`: total period, excluded weekly off days and holidays (with names), counted days, half day when one day and allowed, balance before and expected after.
2. **Validation:** end not before start; overlap with an approved or pending leave blocks ("توجد إجازة أخرى خلال الفترة المحددة"); balance not enough blocks or warns by the negative setting; notice days; eligibility; required attachment uploaded before sending; delegate cannot be themself, and an unavailable delegate (on leave, terminated) is reported.
3. **Submit** `POST Leave/Request`: for oneself, or for another with `HrLeave.Manage`; runs the leave workflow (P4-A1) chosen by days and type; double submission prevented.
4. **Reason** is never shown in the team calendar; a sick leave reason and attachment are visible only to the employee and `HrLeave.ViewAll`.
5. **Task coverage block** in the response: empty with "available after linking with Done" until P15-A3.
6. The response after sending returns the request number, status, and current approver.

## Checks

- [ ] Scenario 2: 5 working days with a holiday in the period are counted correctly, with the balance before and after.
- [ ] An overlapping request is refused with its message.
- [ ] A double click creates one request.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
