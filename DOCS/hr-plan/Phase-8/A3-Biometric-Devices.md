# P8-A3: Biometric devices: devices, employee mapping, raw punches, sync, file import

| Item | Value |
|---|---|
| Status | Not Started |
| Owner | - |
| Depends on | P8-A2 |
| Step | S4: Check-in (section 7) |
| Branch | `feature/hr-s4` |
| Screens | أجهزة البصمة (الأجهزة، ربط الموظفين بالأجهزة، الحركات الخام), ش32 (تبويب جهاز البصمة) |
| Sources | SRS FR-ATT-04; UI/UX section 18; decisions of 2026-12-07 (plan section 2.10) |

Read `00-General-Plan.md` first.

**Device type open:** the device type and how it connects are not decided (plan section 11, point 12). This part builds everything that does not depend on them; the connector for the chosen device is P8-A7.

## Goal

Punches from the biometric devices of every branch reach the same attendance record as web check-in, with their original time, without duplicates, and without losing a punch whose employee is not known yet.

## Scope

1. **BiometricDevice:** name, code (for example `BIO-01`), branch (an active `Location`, P2-A4; count its active devices in `deviceCount` of `Org/GetLocations`, and a branch with active devices is not deactivated: a `Devices` blocker in `SetLocationActive`), network address, connection type (filled by P8-A7), active; computed status (online, offline after the set minutes without a sync), last sync, punches today, enrolled users.
2. **DeviceUser:** the employee's number on the devices, linked to one employee (unique per installation; one number serves all devices of the employee's branches), with the devices where it is enrolled and the number of enrolled fingerprints when the device gives it. Status linked, not linked, needs enrollment.
3. **DevicePunch** (raw, never edited or deleted): device, device user number, time recorded on the device (converted to UTC with the branch time zone), direction when the device gives one, received at, status (matched, duplicate ignored, unknown number pending). A duplicate (same employee within `Attendance.DeviceDuplicateSeconds`, 60) is kept and ignored. A punch from an unlinked number stays pending; linking the number turns its pending punches into attendance punches with their original time. Nothing is dropped silently.
4. **Ways in, built now and independent of the device type:**
   - `IDevicePunchSource`: the interface a connector implements (P8-A7); the sync job calls it per active device.
   - `POST Devices/Punches`: punches pushed by a device or a local agent, with an API key per device (hashed, shown once when created); the same punch twice is stored once (device + number + time).
   - `POST Devices/ImportFile`: a CSV from a device when there is no connection: preview, employee matching, duplicates and unknown numbers reported, then the result; the CSV columns are documented in `API-Contract.md`. Importing the same file twice creates no duplicates.
5. **Sync:** a recurring job every `Attendance.DeviceSyncMinutes` (5) per active device, and `POST Devices/SyncNow` for one device, returning the result (punches pulled, matched, duplicates, unknown numbers). Punches kept on a disconnected device arrive later with their original time, so lateness is counted from that time; the days they touch are processed again (P8-A4). A day inside a published payroll gets an adjustment instead (P8-A5 rule). Each sync writes a `DeviceSyncLog` row.
6. **Endpoints** (`HrAttendance.Manage`): `POST Devices/GetDevices` (filters: company, branch, status), `POST Devices/SaveDevice`, `POST Devices/SetDeviceActive`, `POST Devices/SyncNow`, `POST Devices/GetDeviceUsers`, `POST Devices/MapDeviceUser`, `POST Devices/GetRawPunches` (filters: day, device, status), `POST Devices/ImportFile`; `POST Devices/Punches` (device API key, no user token).

## Checks

- [ ] A punch from an unlinked number stays pending, and linking the number adds it to the employee's day with its original time.
- [ ] A punch repeated within a minute is ignored and shown as a duplicate; the same push or the same file twice creates no duplicates.
- [ ] Punches that arrive late from a disconnected device keep their original time and give no wrong lateness; their day is processed again.
- [ ] A push with a wrong or inactive device key is refused, and nothing is stored.
- [ ] A raw punch is never changed or deleted by any endpoint.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
