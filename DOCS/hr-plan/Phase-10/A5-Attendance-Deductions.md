# P10-A5: Attendance deductions and the month-end review

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P10-A2, P8-A4 |
| Step | S5: My payslip (section 7) |
| Branch | `feature/hr-s5` |
| Screens | خصومات الحضور, ش26 (الحضور: قواعد الخصم التلقائي), ش31 (عمود الخصم), ش16 (خصوماتي المبدئية) |
| Sources | Decisions of 2026-12-07 (plan section 2.10); prototype v3 |

Read `00-General-Plan.md` first.

## Goal

Lateness, early leave, absence, and missing punches become salary deductions automatically, and at month end each one is approved or made an exception with a reason before payroll goes to approval.

## Scope

1. **Rules** (country settings, attendance section, effective-dated): grace minutes (15); after the grace, deduct all late minutes or only the minutes after the grace; the basis (basic, or basic and allowances); month days (30) and day hours (8), so day pay = basis / month days and hour pay = day pay / day hours; absence without permission = one day's pay or two (penalty); missing punch = half a day if not corrected before the month's input cut-off, a full day, or nothing; early leave = minutes x hour pay; a monthly cap in days (by the country's labour law).
2. **AttendanceDeduction:** created by daily processing (P8-A4) for each late, early, absent, or missing-punch day: employee, date, type, quantity (minutes or days), source (the day and its punches, web or device), rule version, status (pending, approved, exception), and for a decision: reason, note, by, at. The amount comes from the package effective on the date (P10-A2) and is fixed when the run is sent for approval. Processing a day again replaces a pending deduction; a decided one changed by a later correction goes back to pending with the reason.
3. **Automatic exception:** an approved leave, business trip request, or justification (P8-A5) for the same day makes the exception by the system, with its source as the reason.
4. **Review screen:** `POST AttendanceDeductions/GetDeductions` (month, status, type, company, branch, department; totals: pending count and amount, approved amount, exceptions amount, and the month's run status), `POST AttendanceDeductions/Approve` (one or several), `POST AttendanceDeductions/ApproveAllPending` (the pending ones of the filter; the result lists each one), `POST AttendanceDeductions/MakeException` (reason from a list: prior permission, business trip outside the office, device or network fault, documented emergency, other; the note is required for "other"; the employee gets full pay), `POST AttendanceDeductions/Undo` (back to pending). Decide: `HrAttendance.DecideDeductions` (new permission, given to HR Manager and Payroll Officer); read: that permission or `HrPayroll.View`. Every decision is in the audit log with its user.
5. **Lock:** decisions lock when the month's run is sent for approval; a rejection by finance opens them again; after publishing, a change becomes an adjustment in the next run (P11-A3).
6. **Daily board** (P8-A4): each row returns its deduction status, and the amount only for the holders of plan section 4.5.
7. **The employee:** `GET AttendanceDeductions/GetMine?month=` returns their own provisional deductions with status and amount, and My HR (`SelfService/GetMyHr`, P4-A5) gets the card; the justification goes through P8-A5 (type "justify lateness or absence").

## Checks

- [ ] With grace 15 and "all minutes", 20 minutes late deducts 20 minutes of hour pay; with "after the grace only", 5 minutes; 14 minutes deducts nothing.
- [ ] One day of absence deducts basis / 30; a missing punch corrected before the cut-off deducts nothing; the monthly cap is applied.
- [ ] An approved permission for the same day makes an automatic exception by the system.
- [ ] An exception without a reason, or "other" without a note, is refused; the decision records its user.
- [ ] "Approve all" approves only the pending ones in the filter and reports each one.
- [ ] Decisions refuse changes while the run awaits approval and open again after a rejection.
- [ ] Finance Approver reads without deciding; a user without the permissions gets no amounts; an employee sees only their own deductions.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
