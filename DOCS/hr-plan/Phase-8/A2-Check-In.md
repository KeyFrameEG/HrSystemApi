# P8-A2: Check-in and check-out

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P8-A1 |
| Step | S4: Check-in (section 7) |
| Branch | `feature/hr-s4` |
| Screens | ش32 |
| Sources | SRS FR-ATT-03; UI/UX section 19; scenario 9; decisions of 2026-12-07 |

Read `00-General-Plan.md` first.

## Goal

An employee checks in and out from the website (on the phone); the check-in button appears only inside the branch radius, the server checks the phone's GPS again, and every failure has a clear result. Device punches (P8-A3) land in the same attendance record.

## Scope

1. `GET Attendance/GetMyDay`: day, shift, branch with its coordinates and radius (`Latitude`, `Longitude`, `AttendanceRadius` of `Location`, P2-A4; the day and the punch times are in the branch `TimeZone`) (so the app shows the button only inside it), the allowed methods and the branch devices (P8-A1), current state (not checked in, checked in at, checked out at), and today's punches with their source (web or device).
2. `POST Attendance/CheckIn` and `POST Attendance/CheckOut`: the server sets the time (UTC + the location's time zone); body has the GPS location (required by the policy) and nothing that sets the time.
3. **Results with a reason and a next step:** web check-in not allowed for this employee (device only), location permission refused (scenario 9, the next step names the branch device), location not found, outside the radius, already checked in, no connection (the client retries; no offline queue). Never a success without saving.
4. The punch is stored raw (source web, coordinates, accuracy, IP and device info for audit) and never edited.

## Checks

- [ ] Scenario 9: refusing location gives a clear failure and the correction path, no success message.
- [ ] Outside the geo-fence is refused when the policy requires it, and accepted when it does not.
- [ ] A second check-in is refused with its message.
- [ ] An employee allowed only the device is refused web check-in with its message.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
