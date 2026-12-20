# P8-A7: Device connector for the chosen device type

| Item | Value |
|---|---|
| Status | Blocked (the device type and connection method are not decided) |
| Owner | - |
| Depends on | P8-A3 |
| Step | S10: Biometric devices (section 7) |
| Branch | `feature/hr-s10` |
| Screens | أجهزة البصمة (إضافة جهاز، مزامنة الآن) |
| Sources | Decisions of 2026-12-07 (plan section 2.10, section 11 point 12) |

Read `00-General-Plan.md` first.

**Blocked:** the device type and how it connects (direct pull from the device, the device pushing to the system, or files only) wait for the project manager. Do not start it before that answer is written here.

## Goal

The devices of the chosen type send their punches to the system through the ways built in P8-A3.

## Scope

1. An `IDevicePunchSource` for the chosen type: pull the punches since the last sync, or receive them through `Devices/Punches`, as the device supports; read the enrolled users and fingerprint counts when the device gives them.
2. The device's clock: a difference from the server time over the set minutes is reported on the device row.
3. Connection settings on `SaveDevice` (address, port, credentials stored encrypted, connection type).
4. A simulator for the checks when no real device is available.

## Checks

- [ ] A sync against the device (or its simulator) pulls new punches only.
- [ ] A connection lost and restored keeps every punch with its original time.
- [ ] Build passes: `dotnet build DoneHR/API/API.csproj`, 0 errors.
- [ ] Every new endpoint is in `API-Contract.md`, every new message is in both `SharedResource` files, and every new permission has its Arabic and English name.
