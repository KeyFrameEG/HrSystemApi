# P8-A2: Check-in and check-out

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P8-A1 |
| Branch | `feature/hr-p8` |
| Screens | ش32 |
| Sources | SRS FR-ATT-03; UI/UX section 19; scenario 9 |

Read `00-General-Plan.md` first.

## Goal

An employee checks in and out from the website (on the phone); the system reads the phone's GPS and accepts only inside the branch radius (decision 2026-12-06), with the server time and a clear result for every failure.

## Scope

1. `GET Attendance/GetMyDay`: day, shift, location, current state (not checked in, checked in at, checked out at).
2. `POST Attendance/CheckIn` and `POST Attendance/CheckOut`: the server sets the time (UTC + the location's time zone); body has the GPS location (required by the policy) and nothing that sets the time.
3. **Results with a reason and a next step:** location permission refused (scenario 9), location not found, outside the radius, location without coordinates, already checked in, no connection (the client retries; no offline queue). Never a success without saving.
4. The punch is stored raw (source web, coordinates, accuracy, IP and device info for audit) and never edited.

## Checks

- [ ] Scenario 9: refusing location gives a clear failure and the correction path, no success message.
- [ ] Outside the geo-fence is refused when the policy requires it, and accepted when it does not.
- [ ] A second check-in is refused with its message.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
